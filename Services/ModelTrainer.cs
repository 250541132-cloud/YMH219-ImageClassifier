using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Vision;
using YMH219_ImageClassifier.Models;

namespace YMH219_ImageClassifier.Services;

/// <summary>Klasör yapısındaki veri setinden model eğitir ve kaydeder.</summary>
public class ModelTrainer
{
    private static readonly string[] Extensions = { ".jpg", ".jpeg", ".png", ".bmp" };
    private readonly MLContext _ml = new(seed: 1);

    // Doğruluk hesabı için kullanılan yardımcı sınıf
    private class EvalRow
    {
        public string Label { get; set; } = "";
        public string PredictedLabel { get; set; } = "";
    }

    public static List<ImageData> LoadImages(string datasetFolder)
    {
        if (!Directory.Exists(datasetFolder))
            throw new DirectoryNotFoundException("Veri seti klasörü bulunamadı: " + datasetFolder);

        var list = new List<ImageData>();
        foreach (string dir in Directory.GetDirectories(datasetFolder))
        {
            string label = Path.GetFileName(dir);
            foreach (string file in Directory.EnumerateFiles(dir))
            {
                if (Extensions.Contains(Path.GetExtension(file).ToLowerInvariant()))
                    list.Add(new ImageData { ImagePath = file, Label = label });
            }
        }
        return list;
    }

    /// <summary>Modeli eğitir, model.zip olarak kaydeder, doğrulama doğruluğunu içeren özet döndürür.</summary>
    public string Train(string datasetFolder, string modelPath, IProgress<string>? progress = null)
    {
        List<ImageData> images = LoadImages(datasetFolder);

        int categoryCount = images.Select(i => i.Label).Distinct().Count();
        if (categoryCount < 2)
            throw new InvalidOperationException(
                "En az 2 kategori (alt klasör) ve her birinde görüntü olmalıdır.");

        progress?.Report($"{images.Count} görüntü, {categoryCount} kategori bulundu.");

        IDataView data = _ml.Data.LoadFromEnumerable(images);
        data = _ml.Data.ShuffleRows(data);

        // Etiketi sayısal anahtara çevir + görüntü dosyasını bayt dizisi olarak yükle
        var preprocess = _ml.Transforms.Conversion
                .MapValueToKey("LabelAsKey", "Label")
            .Append(_ml.Transforms.LoadRawImageBytes("Image", null, "ImagePath"));

        IDataView processed = preprocess.Fit(data).Transform(data);

        var split = _ml.Data.TrainTestSplit(processed, testFraction: 0.2);
        IDataView trainSet = split.TrainSet;
        IDataView validSet = split.TestSet;

        var options = new ImageClassificationTrainer.Options
        {
            FeatureColumnName = "Image",
            LabelColumnName = "LabelAsKey",
            ValidationSet = validSet,
            Arch = ImageClassificationTrainer.Architecture.MobilenetV2,
            Epoch = 30,
            BatchSize = 10,
            LearningRate = 0.01f,
            MetricsCallback = m => progress?.Report(m.ToString()),
            ReuseTrainSetBottleneckCachedValues = true,
            ReuseValidationSetBottleneckCachedValues = true,
            WorkspacePath = Path.Combine(AppContext.BaseDirectory, "workspace")
        };

        var trainingPipeline = _ml.MulticlassClassification.Trainers.ImageClassification(options)
            .Append(_ml.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

        progress?.Report("Eğitim başladı (ilk çalıştırmada hazır ağ indirilir, birkaç dakika sürebilir)...");
        ITransformer model = trainingPipeline.Fit(trainSet);

        // Doğrulama kümesinde basit doğruluk hesabı
        IDataView predictions = model.Transform(validSet);
        var rows = _ml.Data.CreateEnumerable<EvalRow>(predictions, reuseRowObject: false).ToList();
        double accuracy = rows.Count == 0 ? 0 : rows.Count(r => r.Label == r.PredictedLabel) / (double)rows.Count;

        Directory.CreateDirectory(Path.GetDirectoryName(modelPath)!);
        _ml.Model.Save(model, trainSet.Schema, modelPath);

        return $"Eğitim tamamlandı. Doğrulama doğruluğu: %{accuracy * 100:F1}. Model: {modelPath}";
    }
}