#!/usr/bin/env bash
# VeterinerKlinik klasorunun icinde calistir
set -euo pipefail
[ -f Program.cs ] || { echo "Once VeterinerKlinik klasorune gir"; exit 1; }
mkdir -p Mcp Auth
dotnet add package ModelContextProtocol.AspNetCore --version 2.2.0

cat > Services/KlinikSorgulari.cs <<'EOF'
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
EOF

cat > Auth/ApiKey.cs <<'EOF'
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
namespace VeterinerKlinik.Auth;

// Kullaniciya ozel, sifreli ve 7 gun gecerli anahtar
public class ApiAnahtari(IDataProtectionProvider dp)
{
    readonly ITimeLimitedDataProtector p = dp.CreateProtector("ApiKey").ToTimeLimitedDataProtector();
    public string Uret(string userId) => p.Protect(userId, TimeSpan.FromDays(7));
    public string? Coz(string anahtar)
    {
        try { return p.Unprotect(anahtar); }
        catch (CryptographicException) { return null; }
    }
}

public class ApiKeyHandler(IOptionsMonitor<AuthenticationSchemeOptions> o, ILoggerFactory l, UrlEncoder e,
    ApiAnahtari anahtar, UserManager<IdentityUser> users, IUserClaimsPrincipalFactory<IdentityUser> factory)
    : AuthenticationHandler<AuthenticationSchemeOptions>(o, l, e)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ")) return AuthenticateResult.NoResult();
        var id = anahtar.Coz(header[7..].Trim());
        var user = id is null ? null : await users.FindByIdAsync(id);
        if (user is null) return AuthenticateResult.Fail("Gecersiz anahtar");
        return AuthenticateResult.Success(new(await factory.CreateAsync(user), Scheme.Name));
    }
}
EOF

cat > Controllers/ApiController.cs <<'EOF'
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
EOF

cat > Mcp/KlinikAraclari.cs <<'EOF'
using System.ComponentModel;
using System.Security.Claims;
using ModelContextProtocol.Server;
using VeterinerKlinik.Services;
namespace VeterinerKlinik.Mcp;

[McpServerToolType]
public class KlinikAraclari(KlinikSorgulari sorgu, RandevuServisi servis, IHttpContextAccessor http)
{
    string UserId => http.HttpContext!.User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [McpServerTool(Name = "hizmetler"), Description("Hizmetleri ve id'lerini listeler")]
    public Task<List<HizmetDto>> Hizmetler() => sorgu.Hizmetler();

    [McpServerTool(Name = "uygun_saatler"), Description("Verilen gunde bos veteriner ve saatleri listeler")]
    public async Task<List<UygunDto>> UygunSaatler(int hizmetId, [Description("yyyy-MM-dd")] DateOnly tarih) =>
        await sorgu.UygunSaatler(hizmetId, tarih) ?? [];

    [McpServerTool(Name = "asi_takvimi"), Description("Kullanicinin hayvaninin gecmis ve yaklasan asilari")]
    public Task<List<HayvanAsiDto>> AsiTakvimi(string hayvanAdi) => sorgu.AsiTakvimi(UserId, ad: hayvanAdi);

    [McpServerTool(Name = "randevu_olustur"), Description("Bekliyor durumunda randevu olusturur. hayvanId asi_takvimi'nden alinir")]
    public async Task<string> RandevuOlustur(int hayvanId, int hizmetId, int veterinerId,
        [Description("yyyy-MM-ddTHH:mm")] DateTime baslangic) =>
        await servis.Kaydet(UserId, false, 0, hayvanId, hizmetId, veterinerId, baslangic)
            ?? "Randevu olusturuldu, onay bekliyor.";
}
EOF

grep -q AddMcpServer Program.cs || {
sed -i 's/^builder.Services.AddControllersWithViews();/&\nbuilder.Services.AddScoped<VeterinerKlinik.Services.KlinikSorgulari>();\nbuilder.Services.AddSingleton<VeterinerKlinik.Auth.ApiAnahtari>();\nbuilder.Services.AddAuthentication().AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, VeterinerKlinik.Auth.ApiKeyHandler>("ApiKey", null);\nbuilder.Services.AddHttpContextAccessor();\nbuilder.Services.AddMcpServer().WithHttpTransport().WithTools<VeterinerKlinik.Mcp.KlinikAraclari>();/' Program.cs
sed -i 's/^app.MapRazorPages().WithStaticAssets();/&\napp.MapMcp("\/mcp").RequireAuthorization(p => p.AddAuthenticationSchemes("ApiKey").RequireAuthenticatedUser());/' Program.cs
}
dotnet build
