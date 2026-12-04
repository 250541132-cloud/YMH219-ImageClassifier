namespace YMH219_ImageClassifier.Models;

/// <summary>Modelin ham çıktısı.</summary>
public class ModelOutput
{
    public string PredictedLabel { get; set; } = "";
    public float[] Score { get; set; } = Array.Empty<float>();
}