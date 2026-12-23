# Araç Periyodik Bakım Risk Tahmini (ML.NET)

**Sistem Analizi** dersi kapsamında geliştirilmiş, **ML.NET** ve **ASP.NET Core Razor Pages** tabanlı kestirimci araç bakım risk tahmini uygulamasıdır.

Klasik sabit kilometreli (örneğin her 10.000 km'de bir) bakım uyarılarının aksine; aracın sadece kilometresini değil **kullanım tipini, sürüş tarzını, yol koşullarını, yaşını ve son bakımdan bu yana yapılan yolu** birlikte analiz ederek bakım ihtiyacını ve olasılıksal risk yüzdesini (`%`) tahmin eder.

---

## Özellikler

- **ML.NET İkili Sınıflandırma (Binary Classification):** Aracın bakım ihtiyacını (`BakimGerekliMi`) ve olasılık oranını (`Probability`) hesaplar.
- **Otomatik Veri Seti Üretimi:** `Data/AracBakimVerisi.csv` dosyası yoksa uygulama ilk çalıştığında 1.500 satırlık, gerçekçi yıpranma kurallarına ve gürültüye (noise) sahip veri setini otomatik oluşturur.
- **Model Karşılaştırması:** Aynı veri seti üzerinde **FastTree** ve **SDCA Logistic Regression** algoritmalarını yarıştırır, test doğruluk oranı (`Accuracy`) daha yüksek olan modeli otomatik seçip `Data/bakim-modeli.zip` olarak kaydeder.
- **Kişiselleştirilmiş Öneri Notları:** Risk seviyesine ve girilen sürüş koşullarına göre (ör. *bozuk yol + agresif sürüş*, *şehir içi yoğun trafik*) farklı tavsiye metinleri üretir.
- **Modern ve Kullanıcı Dostu Arayüz:** Son kullanıcı için sadeleştirilmiş, anlaşılır ve duyarlı (responsive) web arayüzü sunar.

---

## Kullanılan Teknolojiler

- **C# / .NET** (ASP.NET Core Razor Pages)
- **ML.NET** (`Microsoft.ML`, `Microsoft.ML.FastTree`)
- **HTML5 / CSS3 / Bootstrap**

---

## Proje Yapısı

```text
AracBakimTahmin/
├── Data/
│   ├── AracBakimVerisi.csv       # 1.500 satırlık veri seti (ilk çalıştırmada oluşur)
│   └── bakim-modeli.zip          # Eğitilmiş ve seçilmiş final model
├── Models/
│   └── AracBakimVerisi.cs        # Girdi ve tahmin çıktı veri sınıfları
├── Pages/
│   ├── Index.cshtml              # Web arayüzü (form ve sonuç kartı)
│   ├── Index.cshtml.cs           # Sayfa arka plan kodu (OnPost / tahmin çağrısı)
│   └── Shared/_Layout.cshtml     # Genel sayfa şablonu
├── Services/
│   └── BakimTahminServisi.cs     # Veri üretimi, model eğitimi, yarış ve tahmin servisi
├── Program.cs                    # Uygulama başlangıcı ve servis (Singleton) kaydı
└── README.md
