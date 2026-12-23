using AracBakimTahmin.Models;
using AracBakimTahmin.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AracBakimTahmin.Pages;

public class IndexModel : PageModel
{
    private readonly BakimTahminServisi _tahminServisi;

    public IndexModel(BakimTahminServisi tahminServisi)
    {
        _tahminServisi = tahminServisi;
    }

    [BindProperty]
    public AracBakimVerisi Girdi { get; set; } = new()
    {
        Kilometre = 85000,
        SonBakimdanBeriKm = 7500,
        AracYasi = 6,
        KullanimTipi = "SehirIci",
        SurusTarzi = "Sakin",
        YolKosulu = "DuzAsfalt"
    };

    public bool TahminYapildi { get; set; }
    public bool BakimGerekliMi { get; set; }
    public float RiskYuzdesi { get; set; }
    public string TavsiyeNotu { get; set; } = "";

    // Hocaya algoritma karşılaştırmasını göstermek için
    public string SecilenAlgoritma => _tahminServisi.SecilenAlgoritma;
    public double FastTreeDogruluk => _tahminServisi.FastTreeDogruluk;
    public double SdcaDogruluk => _tahminServisi.SdcaDogruluk;
    public double SecilenDogruluk => _tahminServisi.SecilenDogruluk;

    public void OnGet()
    {
    }

    public void OnPost()
    {
        var sonuc = _tahminServisi.TahminEt(Girdi);

        TahminYapildi = true;
        BakimGerekliMi = sonuc.BakimGerekliMi;
        RiskYuzdesi = MathF.Round(sonuc.Probability * 100, 1);
        TavsiyeNotu = _tahminServisi.TavsiyeNotuOlustur(Girdi, BakimGerekliMi, RiskYuzdesi);
    }
}