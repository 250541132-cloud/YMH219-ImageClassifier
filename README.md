# YMH219-ImageClassifier
ML.NET ile seçilen görüntünün Kedi mi Köpek mi olduğunu tahmin eden Windows Forms uygulaması.

## Kullanılan Teknolojiler
- C# / .NET 10, Windows Forms
- Microsoft.ML, Microsoft.ML.ImageAnalytics, Microsoft.ML.Vision (3.0.1)
- SciSharp.TensorFlow.Redist (2.3.1)
- Hazır ağ: MobileNetV2 (transfer learning)

## Veri Seti ve Eğitim Ortamı
- Veri seti: Kaggle Cats and Dogs - https://www.kaggle.com/datasets/marquis03/cats-and-dogs
- Kategoriler: Kedi, Kopek (toplam 275 görüntü, kategori başına yaklaşık 137)
- Eğitim: CPU, yaklaşık 1 dakika, 20 epoch
- Doğrulama doğruluğu: %100 (veri setinin %20'si doğrulama için ayrıldı; iki sınıflı kedi/köpek ayrımı transfer learning ile kolay olduğu için yüksek çıkmıştır)
- Ayrıca eğitimde kullanılmayan 20 resimle test edildi: 20/20 doğru tahmin

## Kurulum ve Çalıştırma
1. Repoyu klonlayın, `YMH219_ImageClassifier.slnx` dosyasını Visual Studio'da açın.
2. Platformu **x64** yapın, NuGet paketlerini geri yükleyin.
3. Uygulamayı çalıştırıp **Modeli Eğit** ile alt klasörleri kategori olan veri seti klasörünü seçin (ilk eğitimde internet gerekir).
4. **Görsel Seç** ile tahmin alın.

## Temel Özellikler
- Görüntü seçme ve PictureBox'ta gösterme
- Tahmin edilen etiket ve güven skoru
- Tüm sınıfların güven skorlarının listelenmesi
- Klasörden toplu tahmin ve sonuçları CSV'ye kaydetme
- Hatalı dosya ve model için hata yönetimi

## Ekran Görüntüleri

### 1. Tek görüntü tahmini
Seçilen görsel PictureBox'ta gösterilir. Tahmin edilen etiket, güven skoru ve tüm sınıfların skorları sağda listelenir.

![Tek görüntü tahmini](docs/ekran1.png)

### 2. Klasördeki görüntülerin toplu tahmini
Bir klasördeki tüm görseller tahmin edilir (20 görselde 20 doğru tahmin). Sonuçlar log'da listelenir ve CSV olarak kaydedilebilir.

![Toplu tahmin](docs/ekran2.png)

### 3. Hata yönetimi
Model bulunamadığında uygulama çökmez, kullanıcıya uyarı gösterir.

![Hata yönetimi](docs/ekran3.png)

## Bilinen Sınırlamalar
- Küçük veri seti nedeniyle farklı türden görsellerde doğruluk düşebilir.
- Sadece x64 çalışır. Veri seti ve eğitilmiş model repoya dahil değildir.

## Öğrenci
Esmanur Ulu - 250541132