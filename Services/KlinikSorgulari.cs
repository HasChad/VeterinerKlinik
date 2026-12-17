using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
namespace VeterinerKlinik.Services;

public record VeterinerDto(int Id, string AdSoyad, string Uzmanlik, List<string> Hizmetler);
public record HizmetDto(int Id, string Ad, int SureDakika, decimal Ucret);
public record UygunDto(int VeterinerId, string AdSoyad, List<string> Saatler);
public record AsiDto(string AsiAdi, DateOnly Yapildi, DateOnly? SonrakiDoz, bool Yaklasan);
public record HayvanAsiDto(int HayvanId, string Ad, List<AsiDto> Asilar);
public record RaporDto(string Hizmet, int RandevuSayisi, decimal Ciro);

public class KlinikSorgulari(ApplicationDbContext db, RandevuServisi randevu)
{
    public Task<List<VeterinerDto>> Veterinerler() => db.Veterinerler
        .Select(v => new VeterinerDto(v.Id, v.AdSoyad, v.Uzmanlik, v.Hizmetler.Select(h => h.Ad).ToList()))
        .ToListAsync();

    public Task<List<HizmetDto>> Hizmetler() => db.Hizmetler
        .Select(h => new HizmetDto(h.Id, h.Ad, h.SureDakika, h.Ucret)).ToListAsync();

    // Hizmet yoksa null
    public async Task<List<UygunDto>?> UygunSaatler(int hizmetId, DateOnly tarih)
    {
        var hizmet = await db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null) return null;
        var vets = await db.Veterinerler.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId)).ToListAsync();
        var sonuc = new List<UygunDto>();
        foreach (var v in vets)
        {
            var bos = await randevu.BosSaatler(v.Id, hizmet.SureDakika, tarih);
            if (bos.Count > 0)
                sonuc.Add(new(v.Id, v.AdSoyad, bos.Select(t => t.ToString("HH:mm")).ToList()));
        }
        return sonuc;
    }

    // Sadece sahibinin hayvanlari
    public async Task<List<HayvanAsiDto>> AsiTakvimi(string sahipId, int? hayvanId = null, string? ad = null)
    {
        var hayvanlar = await db.EvcilHayvanlar.Include(h => h.Asilar)
            .Where(h => h.SahipId == sahipId && (hayvanId == null || h.Id == hayvanId))
            .ToListAsync();
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        return hayvanlar
            .Where(h => ad == null || h.Ad.Equals(ad, StringComparison.CurrentCultureIgnoreCase))
            .Select(h => new HayvanAsiDto(h.Id, h.Ad, h.Asilar.OrderBy(a => a.YapildigiTarih)
                .Select(a => new AsiDto(a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi, a.SonrakiDozTarihi >= bugun))
                .ToList()))
            .ToList();
    }

    public async Task<List<RaporDto>> Rapor()
    {
        var veri = await db.Randevular
            .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
            .Select(r => new { r.Hizmet!.Ad, r.Ucret }).ToListAsync();
        return veri.GroupBy(x => x.Ad)
            .Select(g => new RaporDto(g.Key, g.Count(), g.Sum(x => x.Ucret))).ToList();
    }
}
