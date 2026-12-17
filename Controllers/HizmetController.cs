using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
namespace VeterinerKlinik.Controllers;

[Authorize(Roles = "Admin"), AutoValidateAntiforgeryToken]
public class HizmetController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.Hizmetler.ToListAsync());

    public async Task<IActionResult> Form(int? id)
    {
        if (id is null) return View(new Hizmet { SureDakika = 30 });
        var h = await db.Hizmetler.FindAsync(id);
        return h is null ? NotFound() : View(h);
    }

    [HttpPost]
    public async Task<IActionResult> Form([Bind("Id,Ad,SureDakika,Ucret")] Hizmet h)
    {
        if (!ModelState.IsValid) return View(h);
        db.Update(h);   // Id = 0 ise ekler
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Sil(int id)
    {
        var h = await db.Hizmetler.FindAsync(id);
        if (h is null) return NotFound();
        if (await db.Randevular.AnyAsync(r => r.HizmetId == id))
            TempData["Hata"] = "Randevusu olan hizmet silinemez.";
        else { db.Remove(h); await db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Index));
    }
}
