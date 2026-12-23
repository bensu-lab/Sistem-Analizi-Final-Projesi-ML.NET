using System.Globalization;
using System.Text;
using AracBakimTahmin.Models;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace AracBakimTahmin.Services;

/// <summary>
/// Veri setini oluşturan, modelleri karşılaştırarak eğiten ve tahmin üreten ana servis.
/// </summary>
public class BakimTahminServisi
{
    private readonly MLContext _mlContext;
    private readonly string _veriYolu;
    private readonly string _modelYolu;
    private ITransformer? _egitilmisModel;

    // Arayüzde hocaya gösterebilmek için eğitim sonuçlarını burada saklıyoruz
    public string SecilenAlgoritma { get; private set; } = "";
    public double FastTreeDogruluk { get; private set; }
    public double SdcaDogruluk { get; private set; }
    public double SecilenDogruluk { get; private set; }

    public BakimTahminServisi(IWebHostEnvironment env)
    {
        _mlContext = new MLContext(seed: 42);
        var dataKlasoru = Path.Combine(env.ContentRootPath, "Data");
        Directory.CreateDirectory(dataKlasoru);

        _veriYolu = Path.Combine(dataKlasoru, "AracBakimVerisi.csv");
        _modelYolu = Path.Combine(dataKlasoru, "bakim-modeli.zip");

        ModeliHazirla();
    }

    private void ModeliHazirla()
    {
        // 1. Veri seti yoksa gerçekçi kurallarla 1500 satırlık CSV üret
        if (!File.Exists(_veriYolu))
        {
            SentetikVeriUret(1500);
        }

        // 2. Veriyi yükle ve %80 eğitim / %20 test olarak ayır
        IDataView tumVeri = _mlContext.Data.LoadFromTextFile<AracBakimVerisi>(
            path: _veriYolu,
            hasHeader: true,
            separatorChar: ',');

        var bolunmusVeri = _mlContext.Data.TrainTestSplit(tumVeri, testFraction: 0.2, seed: 42);

        // 3. Ortak veri hazırlama (Pipeline) adımları
        // Kategorik metin sütunlarını OneHotEncoding ile sayıya çevirip Features altında birleştiriyoruz
        var veriHazirlama = _mlContext.Transforms.Categorical.OneHotEncoding("KullanimTipiEncoded", nameof(AracBakimVerisi.KullanimTipi))
            .Append(_mlContext.Transforms.Categorical.OneHotEncoding("SurusTarziEncoded", nameof(AracBakimVerisi.SurusTarzi)))
            .Append(_mlContext.Transforms.Categorical.OneHotEncoding("YolKosuluEncoded", nameof(AracBakimVerisi.YolKosulu)))
            .Append(_mlContext.Transforms.Concatenate(
                "Features",
                nameof(AracBakimVerisi.Kilometre),
                nameof(AracBakimVerisi.SonBakimdanBeriKm),
                nameof(AracBakimVerisi.AracYasi),
                "KullanimTipiEncoded",
                "SurusTarziEncoded",
                "YolKosuluEncoded"));

        // 4. İki farklı algoritmayı yarıştır: FastTree vs SdcaLogisticRegression
        var fastTreePipeline = veriHazirlama.Append(
            _mlContext.BinaryClassification.Trainers.FastTree(
                labelColumnName: nameof(AracBakimVerisi.BakimGerekliMi),
                featureColumnName: "Features"));

        var sdcaPipeline = veriHazirlama.Append(
            _mlContext.BinaryClassification.Trainers.SdcaLogisticRegression(
                labelColumnName: nameof(AracBakimVerisi.BakimGerekliMi),
                featureColumnName: "Features"));

        var fastTreeModel = fastTreePipeline.Fit(bolunmusVeri.TrainSet);
        var sdcaModel = sdcaPipeline.Fit(bolunmusVeri.TrainSet);

        var fastTreeMetrik = _mlContext.BinaryClassification.Evaluate(
            fastTreeModel.Transform(bolunmusVeri.TestSet),
            labelColumnName: nameof(AracBakimVerisi.BakimGerekliMi));

        var sdcaMetrik = _mlContext.BinaryClassification.Evaluate(
            sdcaModel.Transform(bolunmusVeri.TestSet),
            labelColumnName: nameof(AracBakimVerisi.BakimGerekliMi));

        FastTreeDogruluk = Math.Round(fastTreeMetrik.Accuracy * 100, 1);
        SdcaDogruluk = Math.Round(sdcaMetrik.Accuracy * 100, 1);

        // 5. Daha yüksek doğruluk veren modeli seç ve .zip olarak kaydet
        if (fastTreeMetrik.Accuracy >= sdcaMetrik.Accuracy)
        {
            _egitilmisModel = fastTreeModel;
            SecilenAlgoritma = "FastTree (Ağaç Tabanlı)";
            SecilenDogruluk = FastTreeDogruluk;
        }
        else
        {
            _egitilmisModel = sdcaModel;
            SecilenAlgoritma = "SDCA Logistic Regression";
            SecilenDogruluk = SdcaDogruluk;
        }

        _mlContext.Model.Save(_egitilmisModel, bolunmusVeri.TrainSet.Schema, _modelYolu);
    }

    public BakimTahminSonucu TahminEt(AracBakimVerisi girdi)
    {
        if (_egitilmisModel == null)
        {
            throw new InvalidOperationException("Model henüz eğitilmedi.");
        }

        var engine = _mlContext.Model.CreatePredictionEngine<AracBakimVerisi, BakimTahminSonucu>(_egitilmisModel);
        return engine.Predict(girdi);
    }

    /// <summary>
    /// Girilen sürüş ve araç koşullarına göre birbirinden farklı, gerçekçi tavsiye notu üretir.
    /// </summary>
    public string TavsiyeNotuOlustur(AracBakimVerisi girdi, bool bakimGerekliMi, float riskYuzdesi)
    {
        if (bakimGerekliMi || riskYuzdesi >= 70)
        {
            if (girdi.YolKosulu == "Bozuk" && girdi.SurusTarzi == "Agresif")
                return "Bozuk yol ve agresif sürüş kombinasyonu alt takımı zorlamış. Motor yağına ek olarak amortisör, rotil ve fren balatalarını acilen kontrol ettirin.";

            if (girdi.KullanimTipi == "SehirIci" && girdi.SonBakimdanBeriKm >= 8500)
                return "Yoğun şehir içi dur-kalk trafiği nedeniyle yağ ve kavrama aşınması hızlanmış olabilir. Kısa sürede periyodik bakım randevusu almanız önerilir.";

            if (girdi.AracYasi >= 10 && girdi.Kilometre >= 150000)
                return "Aracın yaşı ve yüksek kilometresi göz önüne alındığında triger kayışı, soğutma sıvısı ve hortum bağlantılarını da kapsayan detaylı bir kontrol yaptırın.";

            return "Bakım periyodu sınırına yaklaşılmış. Motor sağlığını ve yakıt verimliliğini korumak için en yakın zamanda yağ ve filtre değişimi planlayın.";
        }

        if (riskYuzdesi >= 40)
        {
            if (girdi.YolKosulu == "Bozuk")
                return "Henüz acil bakım gerekmiyor ancak bozuk yol kullanımı nedeniyle bir sonraki kontrolde süspansiyon ve lastik balans ayarını gözden geçirin.";

            if (girdi.SurusTarzi == "Agresif")
                return "Acil bir risk görünmüyor fakat agresif sürüş fren ve debriyaj ömrünü kısaltır. Önümüzdeki 1.500 km içinde seviye kontrollerini tekrarlayın.";

            return "Araç durumu şimdilik normal sınırlar içinde. Yaklaşık 1.500 - 2.000 km sonra tekrar değerlendirme yapmanız faydalı olur.";
        }

        return girdi.KullanimTipi == "UzunYol"
            ? "Uzun yol kullanımında motor daha dengeli çalışıyor; mevcut verilerle acil bir bakım ihtiyacı görünmüyor. Güvenli sürüşler."
            : "Periyodik bakım için henüz yeterli payınız var. Rutin lastik basıncı ve sıvı kontrollerini aksatmadan devam edebilirsiniz.";
    }

    private void SentetikVeriUret(int satirSayisi)
    {
        var rnd = new Random(42);
        var kullanimTipleri = new[] { "SehirIci", "UzunYol", "Karma" };
        var surusTarzlari = new[] { "Sakin", "Agresif" };
        var yolKosullari = new[] { "DuzAsfalt", "Bozuk" };

        var sb = new StringBuilder();
        sb.AppendLine("Kilometre,SonBakimdanBeriKm,AracYasi,KullanimTipi,SurusTarzi,YolKosulu,BakimGerekliMi");

        for (int i = 0; i < satirSayisi; i++)
        {
            int aracYasi = rnd.Next(1, 18);
            int kilometre = rnd.Next(10000, 280000);
            int sonBakimKm = rnd.Next(500, 18000);
            string kullanim = kullanimTipleri[rnd.Next(kullanimTipleri.Length)];
            string surus = surusTarzlari[rnd.Next(surusTarzlari.Length)];
            string yol = yolKosullari[rnd.Next(yolKosullari.Length)];

            // Gerçekçi yıpranma puanı hesaplama
            double riskPuani = (sonBakimKm / 1000.0) * 8.0;
            riskPuani += (kilometre / 100000.0) * 10.0;
            riskPuani += aracYasi * 1.2;

            if (kullanim == "SehirIci") riskPuani += 14;
            else if (kullanim == "Karma") riskPuani += 6;

            if (surus == "Agresif") riskPuani += 15;
            if (yol == "Bozuk") riskPuani += 12;

            // Gerçek dünya gürültüsü (her araç aynı anda arıza vermez)
            riskPuani += rnd.Next(-8, 9);

            bool bakimGerekli = riskPuani >= 95;

            sb.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "{0},{1},{2},{3},{4},{5},{6}",
                kilometre, sonBakimKm, aracYasi, kullanim, surus, yol, bakimGerekli ? "true" : "false"));
        }

        File.WriteAllText(_veriYolu, sb.ToString(), Encoding.UTF8);
    }
}