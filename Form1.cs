using System.Globalization;
using System.Text;
using YMH219_ImageClassifier.Models;
using YMH219_ImageClassifier.Services;

namespace YMH219_ImageClassifier;

public partial class Form1 : Form
{
    private readonly ImageClassifierService _classifier = new();
    private readonly ModelTrainer _trainer = new();
    private readonly string _modelPath =
        Path.Combine(AppContext.BaseDirectory, "Model", "model.zip");
    private readonly List<ClassificationResult> _batchResults = new();

    private Button btnTrain = null!, btnLoad = null!, btnSelect = null!,
                   btnBatch = null!, btnSaveCsv = null!;
    private PictureBox pictureBox = null!;
    private Label lblResult = null!;
    private ListBox lstScores = null!;
    private ProgressBar progressBar = null!;
    private TextBox txtLog = null!;

    public Form1()
    {
        InitializeComponent();
        BuildUi();
        Load += Form1_Load;
        FormClosed += (_, _) => _classifier.Dispose();
    }

    // ---------- Arayüz kurulumu ----------
    private void BuildUi()
    {
        Text = "YMH219 - ML.NET Görüntü Sınıflandırıcı";
        Size = new Size(1000, 650);
        MinimumSize = new Size(850, 520);
        StartPosition = FormStartPosition.CenterScreen;

        var topPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 52,
            Padding = new Padding(8),
            WrapContents = false
        };
        btnTrain = MakeButton("Modeli Eğit", BtnTrain_Click);
        btnLoad = MakeButton("Model Yükle", BtnLoad_Click);
        btnSelect = MakeButton("Görsel Seç", BtnSelect_Click);
        btnBatch = MakeButton("Klasörü Toplu Tahmin Et", BtnBatch_Click, 180);
        btnSaveCsv = MakeButton("Sonuçları CSV Kaydet", BtnSaveCsv_Click, 160);
        btnSaveCsv.Enabled = false;
        topPanel.Controls.AddRange(new Control[] { btnTrain, btnLoad, btnSelect, btnBatch, btnSaveCsv });

        pictureBox = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.WhiteSmoke
        };

        var rightPanel = new Panel { Dock = DockStyle.Right, Width = 360, Padding = new Padding(10) };
        lblResult = new Label
        {
            Dock = DockStyle.Top,
            Height = 60,
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            Text = "Henüz tahmin yapılmadı"
        };
        var lblScoresTitle = new Label
        {
            Dock = DockStyle.Top,
            Height = 25,
            Text = "Tüm sınıfların güven skorları:"
        };
        lstScores = new ListBox { Dock = DockStyle.Top, Height = 140, Font = new Font("Consolas", 10) };
        progressBar = new ProgressBar { Dock = DockStyle.Top, Height = 14 };
        txtLog = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical
        };

        // WinForms'ta Dock sırası ters işler: önce Fill, sonra Top'lar sondan başa eklenir
        rightPanel.Controls.Add(txtLog);
        rightPanel.Controls.Add(progressBar);
        rightPanel.Controls.Add(lstScores);
        rightPanel.Controls.Add(lblScoresTitle);
        rightPanel.Controls.Add(lblResult);

        Controls.Add(pictureBox);
        Controls.Add(rightPanel);
        Controls.Add(topPanel);
    }

    private static Button MakeButton(string text, EventHandler onClick, int width = 120)
    {
        var b = new Button { Text = text, Width = width, Height = 34 };
        b.Click += onClick;
        return b;
    }

    // ---------- Yardımcılar ----------
    private void Log(string message) =>
        txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");

    private void SetBusy(bool busy)
    {
        btnTrain.Enabled = btnLoad.Enabled = btnSelect.Enabled = btnBatch.Enabled = !busy;
        btnSaveCsv.Enabled = !busy && _batchResults.Count > 0;
        progressBar.Style = busy ? ProgressBarStyle.Marquee : ProgressBarStyle.Blocks;
        UseWaitCursor = busy;
    }

    private bool EnsureModelLoaded()
    {
        if (_classifier.IsLoaded) return true;
        MessageBox.Show("Önce modeli eğitin veya 'Model Yükle' ile bir model seçin.",
            "Model yok", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        return false;
    }

    private void ShowImage(string path)
    {
        // Dosyayı kilitlemeden yükle
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var img = Image.FromStream(fs);
        var old = pictureBox.Image;
        pictureBox.Image = new Bitmap(img);
        old?.Dispose();
    }

    private void ShowResult(ClassificationResult r)
    {
        lblResult.Text = $"Tahmin: {r.PredictedLabel}\nGüven: %{r.Confidence * 100:F1}";
        lstScores.Items.Clear();
        foreach (var kv in r.AllScores)
            lstScores.Items.Add($"{kv.Key,-15} %{kv.Value * 100,6:F2}");
    }

    // ---------- Olaylar ----------
    private void Form1_Load(object? sender, EventArgs e)
    {
        try
        {
            if (File.Exists(_modelPath))
            {
                _classifier.LoadModel(_modelPath);
                Log("Kayıtlı model yüklendi.");
            }
            else
            {
                Log("Kayıtlı model yok. 'Modeli Eğit' ile eğitim yapın.");
            }
        }
        catch (Exception ex)
        {
            Log("Model yüklenemedi: " + ex.Message);
        }
    }

    private async void BtnTrain_Click(object? sender, EventArgs e)
    {
        using var fbd = new FolderBrowserDialog
        {
            Description = "Alt klasörleri kategori olan veri seti klasörünü seçin (örn. Dataset)"
        };
        if (fbd.ShowDialog() != DialogResult.OK) return;

        SetBusy(true);
        try
        {
            var progress = new Progress<string>(Log);   // UI thread'e güvenle taşır
            string summary = await Task.Run(() => _trainer.Train(fbd.SelectedPath, _modelPath, progress));
            Log(summary);
            _classifier.LoadModel(_modelPath);
            MessageBox.Show(summary, "Eğitim tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Log("HATA: " + ex.Message);
            MessageBox.Show(ex.Message, "Eğitim hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    private void BtnLoad_Click(object? sender, EventArgs e)
    {
        using var ofd = new OpenFileDialog { Filter = "ML.NET modeli|*.zip" };
        if (ofd.ShowDialog() != DialogResult.OK) return;
        try
        {
            _classifier.LoadModel(ofd.FileName);
            Log("Model yüklendi: " + ofd.FileName);
        }
        catch (Exception ex)
        {
            Log("HATA: " + ex.Message);
            MessageBox.Show("Model yüklenemedi:\n" + ex.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async void BtnSelect_Click(object? sender, EventArgs e)
    {
        if (!EnsureModelLoaded()) return;

        using var ofd = new OpenFileDialog { Filter = "Görüntüler|*.jpg;*.jpeg;*.png;*.bmp" };
        if (ofd.ShowDialog() != DialogResult.OK) return;

        SetBusy(true);
        try
        {
            ShowImage(ofd.FileName);
            ClassificationResult result = await Task.Run(() => _classifier.Predict(ofd.FileName));
            ShowResult(result);
            Log($"{Path.GetFileName(ofd.FileName)} → {result.PredictedLabel} (%{result.Confidence * 100:F1})");
        }
        catch (Exception ex) when (ex is FileNotFoundException or NotSupportedException
                                   or OutOfMemoryException or ArgumentException)
        {
            Log("HATA: " + ex.Message);
            MessageBox.Show("Geçersiz veya okunamayan görüntü:\n" + ex.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            Log("HATA: " + ex.Message);
            MessageBox.Show(ex.Message, "Tahmin hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    // Opsiyonel geliştirme: klasördeki tüm görüntüleri tahmin et
    private async void BtnBatch_Click(object? sender, EventArgs e)
    {
        if (!EnsureModelLoaded()) return;

        using var fbd = new FolderBrowserDialog { Description = "Görüntülerin bulunduğu klasörü seçin" };
        if (fbd.ShowDialog() != DialogResult.OK) return;

        string[] files = Directory.EnumerateFiles(fbd.SelectedPath)
            .Where(f => ImageClassifierService.SupportedExtensions
                .Contains(Path.GetExtension(f).ToLowerInvariant()))
            .ToArray();

        if (files.Length == 0)
        {
            MessageBox.Show("Klasörde desteklenen görüntü bulunamadı.", "Bilgi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        SetBusy(true);
        _batchResults.Clear();
        int errors = 0;
        try
        {
            var results = await Task.Run(() =>
            {
                var list = new List<ClassificationResult>();
                foreach (string file in files)
                {
                    try { list.Add(_classifier.Predict(file)); }
                    catch { Interlocked.Increment(ref errors); }
                }
                return list;
            });

            _batchResults.AddRange(results);
            foreach (var r in results)
                Log($"{Path.GetFileName(r.ImagePath)} → {r.PredictedLabel} (%{r.Confidence * 100:F1})");

            Log($"Toplu tahmin bitti: {results.Count} başarılı, {errors} hatalı.");

            // Son tahmin edilen görseli ve sonucunu birlikte göster
            if (_batchResults.Count > 0)
            {
                ShowResult(_batchResults[^1]);
                ShowImage(_batchResults[^1].ImagePath);
            }
        }
        catch (Exception ex)
        {
            Log("HATA: " + ex.Message);
            MessageBox.Show(ex.Message, "Toplu tahmin hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    // Opsiyonel geliştirme: sonuçları dosyaya kaydet
    private void BtnSaveCsv_Click(object? sender, EventArgs e)
    {
        if (_batchResults.Count == 0) return;

        using var sfd = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "tahmin_sonuclari.csv" };
        if (sfd.ShowDialog() != DialogResult.OK) return;

        try
        {
            var sb = new StringBuilder("Dosya;Tahmin;Guven(%)\n");
            foreach (var r in _batchResults)
                sb.AppendLine(string.Join(';', Path.GetFileName(r.ImagePath), r.PredictedLabel,
                    (r.Confidence * 100).ToString("F2", CultureInfo.CurrentCulture)));

            File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));
            Log("CSV kaydedildi: " + sfd.FileName);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Dosya kaydedilemedi:\n" + ex.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}