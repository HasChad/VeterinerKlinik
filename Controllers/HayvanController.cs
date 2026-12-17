using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
namespace VeterinerKlinik.Controllers;

[Authorize, AutoValidateAntiforgeryToken]
public class HayvanController(ApplicationDbContext db) : Controller
{
    string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    DateOnly Bugun => DateOnly.FromDateTime(DateTime.Today);

    // Uye sadece kendi hayvanlarina erisir
    IQueryable<EvcilHayvan> Erisebilir() =>
        User.IsInRole("Admin") || User.IsInRole("Veteriner")
            ? db.EvcilHayvanlar
            : db.EvcilHayvanlar.Where(h => h.SahipId == UserId);

    public async Task<IActionResult> Index() =>
        View(await Erisebilir().Include(h => h.Sahip).ToListAsync());

    public async Task<IActionResult> Detay(int id)
    {
        var h = await Erisebilir().Include(x => x.Asilar).FirstOrDefaultAsync(x => x.Id == id);
        return h is null ? NotFound() : View(h);
    }

    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Form(int? id)
    {
        if (id is null)
            return User.IsInRole("Uye") ? View(new EvcilHayvan { DogumTarihi = Bugun }) : Forbid();
        var h = await Erisebilir().FirstOrDefaultAsync(x => x.Id == id);
        return h is null ? NotFound() : View(h);
    }

    [HttpPost, Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Form([Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan f)
    {
        ModelState.Remove(nameof(f.SahipId));
        if (f.DogumTarihi > Bugun)
            ModelState.AddModelError(nameof(f.DogumTarihi), "Dogum tarihi ileride olamaz.");
        if (!ModelState.IsValid) return View(f);

        EvcilHayvan? h;
        if (f.Id == 0)
        {
            if (!User.IsInRole("Uye")) return Forbid();
            h = new EvcilHayvan { SahipId = UserId };
            db.Add(h);
        }
        else h = await Erisebilir().FirstOrDefaultAsync(x => x.Id == f.Id);
        if (h is null) return NotFound();

        (h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo) = (f.Ad, f.Tur, f.Irk, f.DogumTarihi, f.Kilo);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Sil(int id)
    {
        var h = await Erisebilir().FirstOrDefaultAsync(x => x.Id == id);
        if (h is null) return NotFound();
        if (await db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
            TempData["Hata"] = "Randevusu olan hayvan silinemez.";
        else { db.Remove(h); await db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> AsiForm(int hayvanId, int? id)
    {
        if (!await db.EvcilHayvanlar.AnyAsync(h => h.Id == hayvanId)) return NotFound();
        if (id is null) return View(new AsiKaydi { EvcilHayvanId = hayvanId, YapildigiTarih = Bugun });
        var a = await db.AsiKayitlari.FirstOrDefaultAsync(x => x.Id == id && x.EvcilHayvanId == hayvanId);
        return a is null ? NotFound() : View(a);
    }

    [HttpPost, Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> AsiForm([Bind("Id,EvcilHayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi a)
    {
        if (!await db.EvcilHayvanlar.AnyAsync(h => h.Id == a.EvcilHayvanId)) return NotFound();
        if (a.Id != 0 && !await db.AsiKayitlari.AnyAsync(x => x.Id == a.Id && x.EvcilHayvanId == a.EvcilHayvanId))
            return NotFound();
        if (a.YapildigiTarih > Bugun)
            ModelState.AddModelError(nameof(a.YapildigiTarih), "Tarih ileride olamaz.");
        if (a.SonrakiDozTarihi <= a.YapildigiTarih)
            ModelState.AddModelError(nameof(a.SonrakiDozTarihi), "Sonraki doz daha ileri bir tarih olmali.");
        if (!ModelState.IsValid) return View(a);
        db.Update(a);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Detay), new { id = a.EvcilHayvanId });
    }

    [HttpPost, Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> AsiSil(int id)
    {
        var a = await db.AsiKayitlari.FindAsync(id);
        if (a is null) return NotFound();
        db.Remove(a);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Detay), new { id = a.EvcilHayvanId });
    }
}
