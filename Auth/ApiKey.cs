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
