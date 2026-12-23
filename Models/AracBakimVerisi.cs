using Microsoft.ML.Data;

namespace AracBakimTahmin.Models;

/// <summary>
/// Modelin eğitiminde kullanılan ve tahmin sırasında kullanıcıdan alınan araç bilgileri.
/// </summary>
public class AracBakimVerisi
{
    [LoadColumn(0)]
    public float Kilometre { get; set; }

    [LoadColumn(1)]
    public float SonBakimdanBeriKm { get; set; }

    [LoadColumn(2)]
    public float AracYasi { get; set; }

    [LoadColumn(3)]
    public string KullanimTipi { get; set; } = "SehirIci"; // SehirIci, UzunYol, Karma

    [LoadColumn(4)]
    public string SurusTarzi { get; set; } = "Sakin"; // Sakin, Agresif

    [LoadColumn(5)]
    public string YolKosulu { get; set; } = "DuzAsfalt"; // DuzAsfalt, Bozuk

    // Tahmin edilmeye çalışılan hedef sütun (Label)
    [LoadColumn(6)]
    public bool BakimGerekliMi { get; set; }
}

/// <summary>
/// Eğitilmiş modelin tek bir araç için ürettiği tahmin çıktısı.
/// </summary>
public class BakimTahminSonucu
{
    [ColumnName("PredictedLabel")]
    public bool BakimGerekliMi { get; set; }

    // Modelin verdiği olasılık değeri (0.0 ile 1.0 arası -> % olarak göstereceğiz)
    public float Probability { get; set; }

    public float Score { get; set; }
}