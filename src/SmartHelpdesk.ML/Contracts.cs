using Microsoft.ML;
using Microsoft.ML.Data;

namespace SmartHelpdesk.ML;

public sealed class TicketInput
{
    public string Description { get; set; } = "";
    public string Label { get; set; } = "";
}

public sealed class TicketPrediction
{
    [ColumnName("PredictedLabel")] public string Category { get; set; } = "";
    public float[] Score { get; set; } = [];
}

public static class ModelPipeline
{
    public static readonly string[] Categories = ["card_arrival", "card_not_working", "pending_card_payment", "declined_card_payment", "pending_transfer", "cancel_transfer", "cash_withdrawal_charge", "passcode_forgotten"];
    public static IEstimator<ITransformer> Create(MLContext ml) => ml.Transforms.Conversion.MapValueToKey("Label")
        .Append(ml.Transforms.Text.FeaturizeText("Features", nameof(TicketInput.Description)))
        .Append(ml.MulticlassClassification.Trainers.SdcaMaximumEntropy(new()
        {
            LabelColumnName = "Label", FeatureColumnName = "Features", MaximumNumberOfIterations = 100, NumberOfThreads = 1
        }))
        .Append(ml.Transforms.Conversion.MapKeyToValue("PredictedLabel"));
}
