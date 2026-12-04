using Microsoft.ML;
using Microsoft.ML.Data;
using YMH219_ImageClassifier.Models;

namespace YMH219_ImageClassifier.Services;

/// <summary>Kaydedilmiş modeli yükler ve görüntü tahmini yapar.</summary>
public class ImageClassifierService : IDisposable
{
    public static readonly string[] SupportedExtensions = { ".jpg", ".jpeg", ".png", ".bmp" };

    private readonly MLContext _ml = new();
    private PredictionEngine<ModelInput, ModelOutput>? _engine;
    private string[] _labels = Array.Empty<string>();

    public bool IsLoaded => _engine != null;

    public void LoadModel(string modelPath)
    {
        if (!File.Exists(modelPath))
            throw new FileNotFoundException("Model dosyası bulunamadı. Önce modeli eğitin.", modelPath);

        ITransformer model = _ml.Model.Load(modelPath, out _);
        _engine?.Dispose();
        _engine = _ml.Model.CreatePredictionEngine<ModelInput, ModelOutput>(model);

        // Score dizisindeki sıraya karşılık gelen sınıf adlarını al
        var slotNames = default(VBuffer<ReadOnlyMemory<char>>);
        _engine.OutputSchema["Score"].Annotations.GetValue("SlotNames", ref slotNames);
        _labels = slotNames.DenseValues().Select(l => l.ToString()).ToArray();
    }

    public ClassificationResult Predict(string imagePath)
    {
        if (_engine is null)
            throw new InvalidOperationException("Model yüklenmedi.");
        if (!File.Exists(imagePath))
            throw new FileNotFoundException("Görüntü dosyası bulunamadı.", imagePath);

        string ext = Path.GetExtension(imagePath).ToLowerInvariant();
        if (!SupportedExtensions.Contains(ext))
            throw new NotSupportedException($"Desteklenmeyen dosya türü: {ext}");

        var input = new ModelInput { Image = File.ReadAllBytes(imagePath) };
        ModelOutput output = _engine.Predict(input);

        var scores = output.Score
            .Select((s, i) => new KeyValuePair<string, float>(
                i < _labels.Length ? _labels[i] : $"Sınıf {i}", s))
            .OrderByDescending(k => k.Value)
            .ToList();

        return new ClassificationResult
        {
            ImagePath = imagePath,
            PredictedLabel = output.PredictedLabel,
            Confidence = scores.Count > 0 ? scores[0].Value : 0f,
            AllScores = scores
        };
    }

    public void Dispose() => _engine?.Dispose();
}