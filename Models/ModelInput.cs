namespace YMH219_ImageClassifier.Models;

/// <summary>Eğitilmiş modele verilen girdi (ham görüntü baytları).</summary>
public class ModelInput
{
    public byte[] Image { get; set; } = Array.Empty<byte>();
}