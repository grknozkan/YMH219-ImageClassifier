# YMH219 — ML.NET Vision Studio (Görüntü Sınıflandırma Uygulaması)

> **Nesne Tabanlı Programlama (YMH 219) · Laboratuvar / Ek Uygulama Ödevi**  
> Microsoft ML.NET Kütüphanesi ile Çok Sınıflı Görüntü Sınıflandırma, Olasılık Analizi ve Toplu Klasör Tahmini Yapan Windows Forms Uygulaması

---

## 👨‍🎓 Öğrenci Bilgileri

| Alan | Bilgi |
|---|---|
| **Adı Soyadı** | Gürkan Özkan |
| **Öğrenci Numarası** | 250542023 |
| **Bölüm** | Yazılım Mühendisliği |
| **Üniversite** | Fırat Üniversitesi |
| **Ders** | Nesne Tabanlı Programlama (YMH 219) |
| **GitHub Kullanıcı Adı** | [@grknozkan](https://github.com/grknozkan) |
| **Repository Adı** | [YMH219-ImageClassifier](https://github.com/grknozkan/YMH219-ImageClassifier) |
| **Son Teslim Tarihi** | 06.12.2026 |

---

## 📌 Proje Amacı ve Kısa Açıklama

Bu proje, C# ve Windows Forms ortamında **ML.NET (`Microsoft.ML` & `Microsoft.ML.ImageAnalytics`)** makine öğrenmesi kütüphanesi kullanılarak geliştirilmiş nesne yönelimli bir **Görüntü Sınıflandırma (Image Classification)** masaüstü uygulamasıdır.

Uygulama, etiketli bir görüntü veri seti üzerinden eğitilen çok sınıflı makine öğrenmesi modelini (`models/image_classifier_model.zip`) belleğe yükleyerek kullanıcının seçtiği veya sürükleyip bıraktığı görüntülerin hangi kategoriye ait olduğunu tahmin eder. Seçilen görüntü `PictureBox` üzerinde önizlenir; en yüksek olasılıklı sınıf etiketi yanı sıra **tüm kategorilere ait güven skorları (olasılık yüzdeleri)** hem yatay olasılık çubukları hem de ayrıntılı tablo halinde sunulur. Ayrıca bir klasördeki tüm görüntüleri topluca sınıflandırma, sonuçları **CSV / JSON / TXT** olarak dışa aktarma ve uygulama içinden yeni bir veri setiyle modeli yeniden eğitme yeteneklerine sahiptir.

---

## 📸 Ekran Görüntüleri

### 1. Tekli Görüntü Sınıflandırma, PictureBox Önizleme ve Tüm Sınıfların Güven Skorları
Seçilen görüntünün `PictureBox` üzerinde gösterilmesi, tahmin edilen kategori başlığı, güven yüzdesi ve 5 sınıfın tamamına ait olasılık dağılım grafiği ile tablosu:
![Tekli Görüntü Sınıflandırma](screenshots/01_single_prediction.png)

### 2. Toplu Klasör Tahmini (Batch Prediction) ve Seçili Görüntü İnceleyici
Bir klasördeki tüm görüntülerin tek seferde sınıflandırılması, dağılım özeti ve listeden seçilen satırın anlık görüntü/olasılık önizlemesi:
![Toplu Klasör Tahmini](screenshots/02_batch_prediction.png)

### 3. ML.NET Model Eğitimi, Doğrulama Metrikleri ve Öğrenci Bilgileri
Uygulama içinden etiketli veri seti klasörü seçerek ML.NET modelini eğitme, canlı konsol çıktısı, doğrulama metrikleri (`MicroAccuracy`, `MacroAccuracy`, `LogLoss`) ve proje bilgileri:
![Model Eğitimi ve Proje Bilgisi](screenshots/03_model_training_and_info.png)

---

## 🗂️ Veri Seti ve Eğitim Ortamı Bilgileri

Föydeki kapsam notu doğrultusunda model eğitimi için hafif, taşınabilir ve her bilgisayarda saniyeler içinde çalışabilen **5 kategorili** etiketli bir manzara/ortam görüntü veri seti kullanılmıştır:

| Özellik | Değer / Açıklama |
|---|---|
| **Kategori Sayısı** | **5 Kategori** (`Orman`, `Deniz`, `Gunbatimi`, `KarliDoga`, `GeceSehri`) |
| **Eğitim Veri Seti (`dataset/`)** | Toplam **160 etiketli görüntü** (her kategoride 32 adet `224x224` RGB JPEG görüntü) |
| **Bağımsız Test Örnekleri (`samples/`)** | Eğitimde yer almayan **10 bağımsız test görüntüsü** (her kategoriden 2'şer adet) |
| **Eğitim Donanımı / Ortamı** | **CPU** (`x64` mimari · 16 mantıksal çekirdek · Windows 10/11 · GPU/CUDA gerektirmez) |
| **ML.NET Görüntü Ön-İşleme Hattı** | `MapValueToKey` → `LoadImages` → `ResizeImages (64x64)` → `ExtractPixels (Normalized RGB)` |
| **Sınıflandırma Algoritması** | `LbfgsMaximumEntropy` (Çok sınıflı L-BFGS Softmax Sınıflandırıcı) |
| **Doğrulama Başarısı (%80/%20 Ayrım)** | Mikro Doğruluk: **%100,00** · Makro Doğruluk: **%100,00** · Log-Loss: **0,0444** |
| **Eğitim Süresi & Model Boyutu** | Yaklaşık **5 saniye** (CPU) · Çıktı modeli `image_classifier_model.zip` (~20 KB) |

### Tanımlı Kategoriler
1. **`Orman` (🌲 Orman & Doğa):** Yeşil bitki örtüsü, ağaçlık alan ve doğa manzaraları
2. **`Deniz` (🌊 Deniz & Sahil):** Açık su kütlesi, okyanus, dalga ve kıyı manzaraları
3. **`Gunbatimi` (🌅 Gün Batımı):** Kızıl-turuncu ufuk çizgisi, güneş diski ve alacakaranlık gökyüzü
4. **`KarliDoga` (❄️ Karlı Manzara):** Beyaz kar örtüsü, buzlu dağ zirveleri ve kış görünümleri
5. **`GeceSehri` (🌃 Gece & Şehir):** Karanlık gece gökyüzü altında aydınlatılmış şehir silüeti

> **İpucu:** Uygulamanın **"Model Eğitimi & Proje Bilgisi"** sekmesinden `dataset/<KategoriAdi>/*.jpg` yapısına sahip herhangi bir özel veri seti klasörü (ör. kedi/köpek, meyveler, çiçekler vb.) seçilerek yeni bir ML.NET modeli tek tıkla eğitilebilir.

---

## 🛠️ Kullanılan Teknolojiler ve NuGet Paketleri

| Teknoloji / NuGet Paketi | Sürüm | Kullanım Amacı |
|---|---|---|
| **C# / .NET** | `.NET 10.0-windows` | Nesne yönelimli masaüstü uygulama geliştirme çatısı |
| **Windows Forms (WinForms)** | .NET Desktop SDK | Grafiksel kullanıcı arayüzü (`PictureBox`, `DataGridView`, `TabControl`) |
| **`Microsoft.ML`** | `4.0.0` | `MLContext`, `IDataView`, `PredictionEngine`, model eğitimi (`LbfgsMaximumEntropy`), kaydetme ve yükleme |
| **`Microsoft.ML.ImageAnalytics`** | `4.0.0` | Görüntü yükleme (`LoadImages`), yeniden boyutlandırma (`ResizeImages`) ve piksel vektörü çıkarma (`ExtractPixels`) |
| **`System.Drawing.Common` / GDI+** | Yerleşik Windows | Güvenli `Bitmap` doğrulama, `ConfidenceBarsControl` özel çizimi ve örnek veri seti üretimi |
| **`System.Text.Json`** | Yerleşik .NET | Tahmin sonuçlarının yapılandırılmış JSON formatında dışa aktarılması |

---

## 🏗️ Proje Klasör Yapısı ve Nesne Tabanlı Tasarım (OOP)

Uygulama, **Tek Sorumluluk Prensibi (SRP)** ve **Soyutlama (Abstraction)** ilkelerine uygun olarak katmanlı biçimde yapılandırılmıştır:

```text
YMH219-ImageClassifier/
├── .gitignore                                 # bin/, obj/, .vs/ derleme filtreleri
├── YMH219-ImageClassifier.sln                 # Visual Studio Çözüm Dosyası
├── README.md                                  # Proje dokümantasyonu
├── dataset/                                   # 5 kategorili etiketli eğitim görüntüleri (160 adet)
├── samples/                                   # Bağımsız test görüntüleri (10 adet)
├── models/
│   └── image_classifier_model.zip             # Eğitilmiş ML.NET model dosyası
├── screenshots/                               # Uygulama ekran görüntüleri
│   ├── 01_single_prediction.png
│   ├── 02_batch_prediction.png
│   └── 03_model_training_and_info.png
├── scripts/                                   # Hızlı derleme ve çalıştırma betikleri
│   ├── build.bat
│   └── run.bat
└── src/
    └── ImageClassifierApp/
        ├── Exceptions/                        # Özel hata yönetimi sınıfları
        │   ├── DatasetValidationException.cs
        │   ├── InvalidImageFileException.cs
        │   └── ModelNotReadyException.cs
        ├── Models/                            # Veri şemaları ve alan modelleri
        │   ├── AppStatus.cs
        │   ├── CategoryMetadata.cs
        │   ├── ClassScoreItem.cs
        │   ├── ImageInputData.cs
        │   ├── ImagePredictionSchema.cs
        │   ├── ModelTrainingReport.cs
        │   └── PredictionResult.cs
        ├── Services/
        │   ├── Interfaces/                    # Servis sözleşmeleri (Soyutlama)
        │   │   ├── IImageClassifierService.cs
        │   │   ├── IModelTrainerService.cs
        │   │   └── IPredictionExportService.cs
        │   ├── BatchStatisticsCalculator.cs   # Toplu tahmin dağılım istatistikleri
        │   ├── ImageClassifierService.cs      # PredictionEngine & SlotNames yönetimi
        │   ├── ImageClassifierService.Batch.cs# Asenkron klasör tarama ve tahmin
        │   ├── ImageFileValidator.cs          # Dosya kilitlemeden güvenli görüntü doğrulama
        │   ├── ModelTrainerService.cs         # ML.NET eğitim ve metrik değerlendirme hattı
        │   ├── PredictionExportService.cs     # CSV, JSON ve TXT dışa aktarma servisi
        │   ├── ProjectPaths.cs                # Kök dizin ve varlık yolu çözümleyici
        │   └── SampleDatasetGenerator.cs      # Örnek veri seti üretici
        ├── UI/
        │   ├── ConfidenceBarsControl.cs       # Özel çizimli yatay olasılık çubukları bileşeni
        │   └── UITheme.cs                     # Renk paleti ve arayüz stil yardımcıları
        ├── Forms/
        │   ├── MainForm.cs                    # Olay yönetimi ve servis orkestrasyonu
        │   └── MainForm.Designer.cs           # 3 sekmeli Windows Forms arayüz tasarımı
        ├── AssetBootstrapper.cs               # Komut satırı model eğitimi ve doğrulama aracı
        └── Program.cs                         # Uygulama giriş noktası (STAThread)
```

---

## ✨ Uygulamanın Temel Özellikleri

### 1. Asgari Uygulama Gereksinimleri
- [x] **Etiketli Veri Seti ile ML.NET Modeli:** 5 farklı kategoride etiketlenmiş görüntü veri setiyle eğitilmiş ML.NET modeli projeye dahildir; ayrıca arayüzden yeniden eğitilebilir.
- [x] **Görüntü Seçimi ve Sürükle-Bırak:** Kullanıcı `OpenFileDialog` ile veya doğrudan dosya sürükleyip bırakarak görüntü seçebilir.
- [x] **PictureBox Görüntüleme:** Seçilen görüntü `MemoryStream` üzerinden dosya kilitlenmeden okunarak `PictureBox` kontrolünde ölçekli (`Zoom`) gösterilir.
- [x] **Tahmin Etiketi ve Güven Skoru:** Tahmin edilen kategori adı, açıklaması, olasılık yüzdesi (`%`) ve işlem süresi (`ms`) vurgulu sonuç kartında gösterilir.
- [x] **Kapsamlı Hata Yönetimi:** Bulunamayan dosya, bozuk görüntü baytları, desteklenmeyen dosya uzantısı, eksik/bozuk `.zip` model dosyası ve yetersiz veri seti klasörleri özel istisna sınıflarıyla (`InvalidImageFileException`, `ModelNotReadyException`, `DatasetValidationException`) yakalanarak kullanıcıya anlaşılır mesajlarla bildirilir.

### 2. İsteğe Bağlı Geliştirmeler (Tamamı Uygulandı)
- [x] **Üç veya Daha Fazla Kategori:** 5 ayrı kategori (`Orman`, `Deniz`, `Gunbatimi`, `KarliDoga`, `GeceSehri`) desteklenmektedir.
- [x] **Tüm Sınıfların Güven Skorlarını Listeleme:** ML.NET çıktı şemasındaki `SlotNames` meta verisi okunarak tüm sınıfların olasılık yüzdeleri büyükten küçüğe sıralı olarak hem özel çizimli yatay çubuk grafikte (`ConfidenceBarsControl`) hem de `DataGridView` tablosunda listelenir.
- [x] **Klasördeki Tüm Görüntüleri Toplu Tahmin Etme:** Seçilen bir klasördeki (ve isteğe bağlı alt klasörlerdeki) tüm görüntüler asenkron olarak ilerleme çubuğu (`ProgressBar`) eşliğinde sınıflandırılır; tablodan seçilen her satır sağ panelde anlık incelenebilir.
- [x] **Tahmin Sonuçlarını Dosyaya Kaydetme:** Tekli tahmin geçmişi ve toplu klasör sonuçları UTF-8 BOM destekli **`.csv`**, yapılandırılmış **`.json`** veya biçimlendirilmiş **`.txt`** raporu olarak kaydedilebilir.

---

## 🚀 Kurulum ve Çalıştırma Adımları

### Ön Gereksinimler
- **İşletim Sistemi:** Windows 10 veya Windows 11 (64-bit)
- **.NET SDK:** .NET 10.0 SDK (Visual Studio 2022+ veya `dotnet` CLI)

### Adım 1: Depoyu Klonlayın
```bash
git clone https://github.com/grknozkan/YMH219-ImageClassifier.git
cd YMH219-ImageClassifier
```

### Adım 2: NuGet Paketlerini Geri Yükleyin ve Derleyin
```bash
dotnet build YMH219-ImageClassifier.sln
```
*(Alternatif olarak `scripts\build.bat` dosyasına çift tıklayabilirsiniz.)*

### Adım 3: Uygulamayı Çalıştırın
```bash
dotnet run --project src/ImageClassifierApp/ImageClassifierApp.csproj
```
*(Alternatif olarak `scripts\run.bat` dosyasına çift tıklayabilir veya `YMH219-ImageClassifier.sln` dosyasını Visual Studio ile açıp **F5** tuşuna basabilirsiniz.)*

---

## ⚠️ Bilinen Sınırlamalar ve Geliştirme Notları

- **Öznitelik Çıkarımı ve Kapsam:** Eğitim süresini birkaç saniyede tutmak ve harici C++/GPU bağımlılığı olmadan her bilgisayarda çalışabilirliği garanti altına almak amacıyla görüntüler `64x64` RGB piksel matrisine dönüştürülerek `LbfgsMaximumEntropy` çok sınıflı lojistik regresyon modeliyle eğitilmiştir. Çok karmaşık nesne içi detaylar gerektiren büyük ölçekli veri setleri (ör. yüzlerce hayvan türü) için derin evrişimli sinir ağları (`ResNet` / `Vision` transfer öğrenme) tercih edilebilir.
- **Model Taşınabilirliği:** ML.NET `LoadImages` adımında bağıl kök klasör boş bırakılıp çalışma zamanında tam dosya yolu (`Path.GetFullPath`) gönderildiği için eğitilen `.zip` modeli farklı bilgisayarlarda ve sürücü harflerinde (`C:\`, `D:\` vb.) yeniden eğitime gerek kalmadan doğrudan çalışır.
- **Bellek ve Dosya Kilidi Yönetimi:** Windows Forms `Image.FromFile` metodunun oluşturduğu dosya kilidini önlemek için görüntüler `ImageFileValidator` içerisinde `MemoryStream` aracılığıyla doğrulanıp klonlanmakta, önceki `Bitmap` örnekleri `Dispose()` edilerek bellek sızıntıları engellenmektedir.

---

## ✅ Teslim Kontrol Listesi

- [x] Depo adı föyde belirtilen `YMH219-ImageClassifier` kuralına uygun oluşturuldu.
- [x] `bin/`, `obj/`, `.vs/` gibi derleme klasörleri `.gitignore` ile dışarıda bırakıldı.
- [x] `README.md` dosyasında proje amacı, veri seti ve CPU eğitim ortamı, kullanılan paketler, çalıştırma adımları, öğrenci bilgileri ve 3 adet ekran görüntüsü yer alıyor.
- [x] Geliştirme sürecini adım adım yansıtan anlamlı ve aşamalı Git commit geçmişi oluşturuldu.
