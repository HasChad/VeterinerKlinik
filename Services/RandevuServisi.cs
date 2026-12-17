using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
namespace VeterinerKlinik.Services;

public class RandevuServisi(ApplicationDbContext db)
{
    // Bir veterinerin o gun, verilen sureye uyan bos saatleri
    public async Task<List<DateTime>> BosSaatler(int veterinerId, int sure, DateOnly tarih, int haricId = 0)
    {
        var araliklar = await db.Musaitlikler
            .Where(m => m.VeterinerId == veterinerId && m.Gun == tarih.DayOfWeek).ToListAsync();
        var dolu = await GununRandevulari(tarih).Where(r => r.VeterinerId == veterinerId && r.Id != haricId).ToListAsync();
        var sonuc = new List<DateTime>();
        foreach (var a in araliklar.OrderBy(a => a.Baslangic))
            for (var t = tarih.ToDateTime(a.Baslangic); t.AddMinutes(sure) <= tarih.ToDateTime(a.Bitis); t = t.AddMinutes(15))
                if (t > DateTime.Now && !dolu.Any(r => Cakisir(r, t, sure)))
                    sonuc.Add(t);
        return sonuc;
    }

    // Basarili ise null, degilse hata mesaji doner. id = 0 yeni randevu
    public async Task<string?> Kaydet(string userId, bool admin, int id, int hayvanId, int hizmetId, int veterinerId, DateTime baslangic)
    {
        if (!await db.EvcilHayvanlar.AnyAsync(h => h.Id == hayvanId && (admin || h.SahipId == userId)))
            return "Evcil hayvan bulunamadi.";
        var hizmet = await db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null) return "Hizmet bulunamadi.";
        if (!await db.Veterinerler.AnyAsync(v => v.Id == veterinerId && v.Hizmetler.Any(h => h.Id == hizmetId)))
            return "Bu veteriner secilen hizmeti vermiyor.";

        var r = id == 0 ? new Randevu() : await db.Randevular.FirstOrDefaultAsync(x => x.Id == id
            && (admin || x.EvcilHayvan!.SahipId == userId));
        if (r is null) return "Randevu bulunamadi.";
        if (r.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
            return "Bu randevu degistirilemez.";
        if (baslangic <= DateTime.Now) return "Gecmis bir zamana randevu alinamaz.";

        var tarih = DateOnly.FromDateTime(baslangic);
        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        var saat = TimeOnly.FromDateTime(baslangic);
        var musait = (await db.Musaitlikler
                .Where(m => m.VeterinerId == veterinerId && m.Gun == baslangic.DayOfWeek).ToListAsync())
            .Any(m => saat >= m.Baslangic && bitis <= tarih.ToDateTime(m.Bitis));
        var cakisma = (await GununRandevulari(tarih)
                .Where(x => x.Id != id && (x.VeterinerId == veterinerId || x.EvcilHayvanId == hayvanId)).ToListAsync())
            .Any(x => Cakisir(x, baslangic, hizmet.SureDakika));

        if (!musait || cakisma)
        {
            var bos = await BosSaatler(veterinerId, hizmet.SureDakika, tarih, id);
            var neden = !musait ? "Veteriner bu saatte musait degil." : "Bu saat baska bir randevuyla cakisiyor.";
            return neden + " Uygun saatler: " + (bos.Count == 0 ? "yok" : string.Join(", ", bos.Select(t => t.ToString("HH:mm"))));
        }

        (r.EvcilHayvanId, r.HizmetId, r.VeterinerId, r.Baslangic) = (hayvanId, hizmetId, veterinerId, baslangic);
        (r.SureDakika, r.Ucret, r.Durum) = (hizmet.SureDakika, hizmet.Ucret, RandevuDurumu.Bekliyor);
        if (id == 0) db.Add(r);
        await db.SaveChangesAsync();
        return null;
    }

    IQueryable<Randevu> GununRandevulari(DateOnly tarih)
    {
        var bas = tarih.ToDateTime(TimeOnly.MinValue);
        var son = bas.AddDays(1);
        return db.Randevular.Where(r => r.Baslangic >= bas && r.Baslangic < son
            && r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.Iptal);
    }

    static bool Cakisir(Randevu r, DateTime bas, int sure) =>
        r.Baslangic < bas.AddMinutes(sure) && bas < r.Baslangic.AddMinutes(r.SureDakika);
}
