using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
namespace VeterinerKlinik.Controllers;

[Authorize, AutoValidateAntiforgeryToken]
public class RandevuController(ApplicationDbContext db, RandevuServisi servis) : Controller
{
    string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    bool Admin => User.IsInRole("Admin");

    IQueryable<Randevu> Erisebilir() =>
        Admin ? db.Randevular
        : User.IsInRole("Veteriner") ? db.Randevular.Where(r => r.Veteriner!.KullaniciId == UserId)
        : db.Randevular.Where(r => r.EvcilHayvan!.SahipId == UserId);

    public async Task<IActionResult> Index() => View(await Erisebilir()
        .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
        .OrderByDescending(r => r.Baslangic).ToListAsync());

    async Task Listeler()
    {
        ViewBag.Hayvanlar = await db.EvcilHayvanlar.Where(h => Admin || h.SahipId == UserId).ToListAsync();
        ViewBag.Hizmetler = await db.Hizmetler.ToListAsync();
        ViewBag.Veterinerler = await db.Veterinerler.ToListAsync();
    }

    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Form(int? id)
    {
        var r = id is null ? new Randevu { Baslangic = DateTime.Today.AddDays(1).AddHours(10) }
            : await Erisebilir().FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound();
        await Listeler();
        return View(r);
    }

    [HttpPost, Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Form(int id, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic)
    {
        var hata = await servis.Kaydet(UserId, Admin, id, evcilHayvanId, hizmetId, veterinerId, baslangic);
        if (hata is null) return RedirectToAction(nameof(Index));
        ModelState.Clear();
        ViewBag.Hata = hata;
        await Listeler();
        return View(new Randevu { Id = id, EvcilHayvanId = evcilHayvanId, HizmetId = hizmetId,
                                  VeterinerId = veterinerId, Baslangic = baslangic });
    }

    [HttpPost]
    public async Task<IActionResult> Durum(int id, RandevuDurumu yeni, string? not)
    {
        var r = await Erisebilir().FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound();
        var personel = Admin || User.IsInRole("Veteriner");
        var gecerli = (r.Durum, yeni) switch
        {
            (RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi or RandevuDurumu.Reddedildi) => personel,
            (RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi) => personel && !string.IsNullOrWhiteSpace(not) && not.Length <= 2000,
            (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi, RandevuDurumu.Iptal) => !User.IsInRole("Veteriner"),
            _ => false
        };
        if (!gecerli) TempData["Hata"] = "Islem yapilamadi. Tamamlamak icin muayene notu gerekli.";
        else
        {
            r.Durum = yeni;
            if (yeni == RandevuDurumu.Tamamlandi) r.MuayeneNotu = not;
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Sil(int id)
    {
        var r = await db.Randevular.FindAsync(id);
        if (r is null) return NotFound();
        db.Remove(r);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
