using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using CsvHelper;
using Microsoft.ML;
using SmartHelpdesk.ML;

var root = Path.GetFullPath(args.Length > 1 ? args[1] : Path.Combine(AppContext.BaseDirectory, "../../../../../"));
var command = args.FirstOrDefault() ?? "smoke-train";
var smoke = command.StartsWith("smoke");
var dir = Path.Combine(root, "artifacts", smoke ? "smoke" : "models");
Directory.CreateDirectory(dir);
var modelPath = Path.Combine(dir, "model.zip");
var ml = new MLContext(seed: 42);
var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
var reports = Path.Combine(root, "artifacts/reports");
Directory.CreateDirectory(reports);
List<TicketInput> Read(string split)
{
    using var reader = new StreamReader(Path.Combine(root, "data/prepared", split + ".csv"));
    using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);
    csv.Read(); csv.ReadHeader();
    var rows = new List<TicketInput>();
    while (csv.Read()) rows.Add(new() { Description = csv.GetField("text")!, Label = csv.GetField("category")! });
    return rows;
}

if (command is "smoke-train" or "train")
{
    var rows = Read("train");
    if (smoke) rows = rows.GroupBy(x => x.Label).SelectMany(g => g.Take(12)).ToList();
    var data = ml.Data.LoadFromEnumerable(rows);
    var timer = Stopwatch.StartNew();
    var model = ModelPipeline.Create(ml).Fit(data);
    ml.Model.Save(model, data.Schema, modelPath);
    var hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(modelPath))).ToLowerInvariant();
    var metadata = new { version = "banking8-" + hash[..12], modelSha256 = hash, trainedAtUtc = DateTime.UtcNow,
        algorithm = "ML.NET FeaturizeText + SdcaMaximumEntropy", seed = 42, iterations = 100, threads = 1,
        input = "Description only", examples = rows.Count, smoke, trainingSeconds = timer.Elapsed.TotalSeconds,
        categories = ModelPipeline.Categories,
        dataset = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(Path.Combine(root, "data/prepared/manifest.json"))) };
    File.WriteAllText(Path.Combine(dir, "metadata.json"), JsonSerializer.Serialize(metadata, jsonOptions));
    Console.WriteLine($"Saved {modelPath}; {rows.Count} examples; {timer.Elapsed.TotalSeconds:F2}s; {hash}");
    if (!smoke)
    {
        using var engine = ml.Model.CreatePredictionEngine<TicketInput, TicketPrediction>(model);
        Evaluate("validation", Read("validation"), x => engine.Predict(x).Category, "ml");
        Evaluate("validation", Read("validation"), x => KeywordBaseline.Predict(x.Description), "baseline");
    }
}
else if (command is "smoke-predict" or "predict")
{
    var model = ml.Model.Load(modelPath, out _);
    using var engine = ml.Model.CreatePredictionEngine<TicketInput, TicketPrediction>(model);
    var prediction = engine.Predict(new() { Description = args.Length > 2 ? args[2] : "My card has not arrived in the mail yet" });
    if (!ModelPipeline.Categories.Contains(prediction.Category)) throw new Exception("Unknown predicted label");
    Console.WriteLine(JsonSerializer.Serialize(new { processId = Environment.ProcessId, reloaded = modelPath, prediction.Category, score = prediction.Score.Max() }, jsonOptions));
}
else if (command == "evaluate")
{
    if (!File.Exists(Path.Combine(root, "docs/experiment-freeze.json"))) throw new Exception("Freeze model choices before final evaluation");
    var model = ml.Model.Load(modelPath, out _);
    using var engine = ml.Model.CreatePredictionEngine<TicketInput, TicketPrediction>(model);
    var rows = Read("test");
    Evaluate("test", rows, x => engine.Predict(x).Category, "ml");
    Evaluate("test", rows, x => KeywordBaseline.Predict(x.Description), "baseline");
}
else throw new ArgumentException("Use smoke-train, smoke-predict, train, predict or evaluate");

void Evaluate(string split, List<TicketInput> rows, Func<TicketInput, string> predict, string method)
{
    foreach (var row in rows.Take(30)) predict(row); // JIT/engine warmup excluded
    var samples = new List<double>();
    var predictions = new List<string>();
    foreach (var row in rows)
    {
        var start = Stopwatch.GetTimestamp();
        predictions.Add(predict(row));
        samples.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
    }
    var classes = ModelPipeline.Categories;
    var perClass = classes.Select(c =>
    {
        var tp = rows.Where((r, i) => r.Label == c && predictions[i] == c).Count();
        var fp = rows.Where((r, i) => r.Label != c && predictions[i] == c).Count();
        var fn = rows.Where((r, i) => r.Label == c && predictions[i] != c).Count();
        double precision = tp + fp == 0 ? 0 : (double)tp / (tp + fp), recall = tp + fn == 0 ? 0 : (double)tp / (tp + fn);
        return new { category = c, support = tp + fn, tp, fp, fn, precision, recall, f1 = precision + recall == 0 ? 0 : 2 * precision * recall / (precision + recall) };
    }).ToArray();
    samples.Sort();
    var matrixLabels = classes.Append("unclassified").ToArray();
    var matrix = classes.Select(c => matrixLabels.Select(p => rows.Where((r, i) => r.Label == c && predictions[i] == p).Count()).ToArray()).ToArray();
    var output = new { method, split, examples = rows.Count, accuracy = (double)rows.Where((r, i) => r.Label == predictions[i]).Count() / rows.Count,
        macroF1 = perClass.Average(c => c.f1), unclassified = predictions.Count(p => p == "unclassified"), perClass,
        confusionMatrix = new { rowLabels = classes, columnLabels = matrixLabels, counts = matrix },
        latency = new { methodology = "30 warmup calls; one sequential pass; Stopwatch per single prediction; excludes model load, network, DB; no engine creation; no forced GC. Same process/architecture, separate method passes.",
            meanMilliseconds = samples.Average(), medianMilliseconds = samples[samples.Count / 2], p95Milliseconds = samples[(int)Math.Ceiling(samples.Count * .95) - 1],
            architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(), os = System.Runtime.InteropServices.RuntimeInformation.OSDescription, runtime = Environment.Version.ToString() },
        modelSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(modelPath))).ToLowerInvariant(), measuredAtUtc = DateTime.UtcNow };
    File.WriteAllText(Path.Combine(reports, $"{split}-{method}.json"), JsonSerializer.Serialize(output, jsonOptions));
    using var writer = new StreamWriter(Path.Combine(reports, $"{split}-{method}-predictions.csv"));
    writer.WriteLine("exampleSha256,trueLabel,predictedLabel");
    for (var i = 0; i < rows.Count; i++) writer.WriteLine($"{Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(rows[i].Description))).ToLowerInvariant()},{rows[i].Label},{predictions[i]}");
    Console.WriteLine($"{split} {method}: accuracy={output.accuracy:F4}; macro-F1={output.macroF1:F4}; n={rows.Count}");
}
