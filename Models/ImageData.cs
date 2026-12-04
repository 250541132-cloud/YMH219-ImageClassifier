namespace YMH219_ImageClassifier.Models;

/// <summary>Eğitim verisindeki bir satır: görüntü yolu + etiket.</summary>
public class ImageData
{
    public string ImagePath { get; set; } = "";
    public string Label { get; set; } = "";
}