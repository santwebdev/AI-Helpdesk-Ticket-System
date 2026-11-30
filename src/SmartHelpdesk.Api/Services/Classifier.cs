using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.ML;
using SmartHelpdesk.ML;

namespace SmartHelpdesk.Api.Services;

public record Classification(string Code, float Score, string ModelVersion);
public interface ITicketClassifier { Classification? Predict(string description); }

// Singleton lock serializes load + Predict. PredictionEngine is explicitly not thread-safe.
// A small local demo favors this bounded-memory approach over a pool; no retraining in the API.
public sealed class SavedModelClassifier(IConfiguration config, IWebHostEnvironment env, ILogger<SavedModelClassifier> logger) : ITicketClassifier, IDisposable
{
    private readonly object gate = new();
    private PredictionEngine<TicketInput, TicketPrediction>? engine;
    private string? version;
    private readonly string path = Path.GetFullPath(config["Paths:Model"] ?? "../../artifacts/models/model.zip", env.ContentRootPath);
    public Classification? Predict(string description)
    {
        lock (gate)
        {
            try
            {
                if (!File.Exists(path)) return null;
                if (engine == null)
                {
                    var ml = new MLContext();
                    var hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
                    using var metadata = JsonDocument.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(path)!, "metadata.json")));
                    if (metadata.RootElement.GetProperty("modelSha256").GetString() != hash) throw new InvalidDataException("Model and metadata hash differ");
                    version = metadata.RootElement.GetProperty("version").GetString()!;
                    engine = ml.Model.CreatePredictionEngine<TicketInput, TicketPrediction>(ml.Model.Load(path, out _));
                    logger.LogInformation("Loaded model {ModelVersion}", version);
                }
                var p = engine.Predict(new() { Description = description });
                var score = p.Score.Length == 0 ? float.NaN : p.Score.Max();
                return !float.IsFinite(score) || string.IsNullOrWhiteSpace(p.Category) ? null : new(p.Category, score, version!);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Classification unavailable; ticket will require human review");
                engine?.Dispose(); engine = null;
                return null;
            }
        }
    }
    public void Dispose() { lock (gate) engine?.Dispose(); }
}
