using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
namespace VeterinerKlinik.Controllers;

[Authorize(Roles = "Admin"), AutoValidateAntiforgeryToken]
public class VeterinerController(ApplicationDbContext db, UserManager<IdentityUser> users) : Controller
{
    // Klinik calisma saatleri
    static readonly TimeOnly Acilis = new(9, 0), Kapanis = new(18, 0);

    public async Task<IActionResult> Index() =>
        View(await db.Veterinerler.Include(v => v.Hizmetler).ToListAsync());

    public async Task<IActionResult> Form(int? id)
    {
        var f = new VeterinerForm();
        if (id is not null)
        {
            var v = await db.Veterinerler.Include(x => x.Hizmetler).FirstOrDefaultAsync(x => x.Id == id);
            if (v is null) return NotFound();
            f = new() { Id = v.Id, AdSoyad = v.AdSoyad, Uzmanlik = v.Uzmanlik,
                        HizmetIds = v.Hizmetler.Select(h => h.Id).ToList() };
        }
        ViewBag.Hizmetler = await db.Hizmetler.ToListAsync();
        return View(f);
    }

    [HttpPost]
    public async Task<IActionResult> Form(VeterinerForm f)
    {
        var v = f.Id == 0 ? new Veteriner()
            : await db.Veterinerler.Include(x => x.Hizmetler).FirstOrDefaultAsync(x => x.Id == f.Id);
        if (v is null) return NotFound();

        if (f.Id == 0 && (f.Email is null || f.Sifre is null))
            ModelState.AddModelError("", "E-posta ve sifre zorunlu.");

        if (ModelState.IsValid && f.Id == 0)
        {
            var u = new IdentityUser { UserName = f.Email, Email = f.Email, EmailConfirmed = true };
            var sonuc = await users.CreateAsync(u, f.Sifre!);
            if (sonuc.Succeeded)
            {
                await users.AddToRoleAsync(u, "Veteriner");
                v.KullaniciId = u.Id;
                db.Add(v);
            }
            else foreach (var e in sonuc.Errors) ModelState.AddModelError("", e.Description);
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Hizmetler = await db.Hizmetler.ToListAsync();
            return View(f);
        }
        v.AdSoyad = f.AdSoyad;
        v.Uzmanlik = f.Uzmanlik;
        v.Hizmetler = await db.Hizmetler.Where(h => f.HizmetIds.Contains(h.Id)).ToListAsync();
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Sil(int id)
    {
        var v = await db.Veterinerler.FindAsync(id);
        if (v is null) return NotFound();
        if (await db.Randevular.AnyAsync(r => r.VeterinerId == id))
            TempData["Hata"] = "Randevusu olan veteriner silinemez.";
        else
        {
            var u = v.KullaniciId is null ? null : await users.FindByIdAsync(v.KullaniciId);
            db.Remove(v);
            await db.SaveChangesAsync();
            if (u is not null) await users.DeleteAsync(u);
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Saatler(int id)
    {
        var v = await db.Veterinerler.Include(x => x.Musaitlikler).FirstOrDefaultAsync(x => x.Id == id);
        return v is null ? NotFound() : View(v);
    }

    [HttpPost]
    public async Task<IActionResult> SaatEkle(int veterinerId, DayOfWeek gun, TimeOnly baslangic, TimeOnly bitis)
    {
        if (!await db.Veterinerler.AnyAsync(v => v.Id == veterinerId)) return NotFound();
        if (!ModelState.IsValid || baslangic >= bitis || baslangic < Acilis || bitis > Kapanis)
            TempData["Hata"] = $"Saatler {Acilis:HH\\:mm}-{Kapanis:HH\\:mm} arasinda ve sirali olmali.";
        else if (await db.Musaitlikler.AnyAsync(m => m.VeterinerId == veterinerId && m.Gun == gun
                     && m.Baslangic < bitis && baslangic < m.Bitis))
            TempData["Hata"] = "Bu aralik mevcut bir saatle cakisiyor.";
        else
        {
            db.Add(new Musaitlik { VeterinerId = veterinerId, Gun = gun, Baslangic = baslangic, Bitis = bitis });
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Saatler), new { id = veterinerId });
    }

    [HttpPost]
    public async Task<IActionResult> SaatSil(int id)
    {
        var m = await db.Musaitlikler.FindAsync(id);
        if (m is null) return NotFound();
        db.Remove(m);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Saatler), new { id = m.VeterinerId });
    }
}
