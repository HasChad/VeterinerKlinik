using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Auth;
using VeterinerKlinik.Data;
using VeterinerKlinik.Services;
namespace VeterinerKlinik.Controllers;

public record RandevuIstek(int HayvanId, int HizmetId, int VeterinerId, DateTime Baslangic);

[ApiController, Route("api")]
public class ApiController(KlinikSorgulari sorgu, RandevuServisi servis, ApplicationDbContext db) : ControllerBase
{
    const string Semalar = "Identity.Application,ApiKey";
    string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("token"), Authorize]
    public string Token([FromServices] ApiAnahtari a) => a.Uret(UserId);

    [HttpGet("veterinerler")]
    public async Task<IActionResult> Veterinerler() => Ok(await sorgu.Veterinerler());

    [HttpGet("uygun")]
    public async Task<IActionResult> Uygun(int hizmetId, DateOnly tarih) =>
        await sorgu.UygunSaatler(hizmetId, tarih) is { } s ? Ok(s) : NotFound();

    [HttpGet("hayvanlar/{id:int}/asilar"), Authorize(AuthenticationSchemes = Semalar)]
    public async Task<IActionResult> Asilar(int id) =>
        (await sorgu.AsiTakvimi(UserId, id)).FirstOrDefault() is { } h ? Ok(h) : NotFound();

    [HttpGet("raporlar/hizmet"), Authorize(AuthenticationSchemes = Semalar, Roles = "Admin")]
    public async Task<IActionResult> Rapor() => Ok(await sorgu.Rapor());

    [HttpPost("randevular"), Authorize(AuthenticationSchemes = "ApiKey")]
    public async Task<IActionResult> Olustur(RandevuIstek i)
    {
        var hata = await servis.Kaydet(UserId, false, 0, i.HayvanId, i.HizmetId, i.VeterinerId, i.Baslangic);
        if (hata is not null) return BadRequest(new { hata });
        var id = await db.Randevular.Where(r => r.EvcilHayvanId == i.HayvanId && r.Baslangic == i.Baslangic)
            .MaxAsync(r => r.Id);
        return Created($"/api/randevular/{id}", new { id, durum = "Bekliyor" });
    }
}
