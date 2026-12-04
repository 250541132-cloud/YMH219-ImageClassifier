namespace YMH219_ImageClassifier.Models;

/// <summary>Arayüzün kullandığı, yorumlanmış tahmin sonucu.</summary>
public class ClassificationResult
{
    public string ImagePath { get; init; } = "";
    public string PredictedLabel { get; init; } = "";
    public float Confidence { get; init; }
    public IReadOnlyList<KeyValuePair<string, float>> AllScores { get; init; }
        = new List<KeyValuePair<string, float>>();
}