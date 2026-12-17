using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
namespace VeterinerKlinik.Data;

public class UyeClaimsFactory(UserManager<IdentityUser> users, RoleManager<IdentityRole> roles,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<IdentityUser, IdentityRole>(users, roles, options)
{
    public override async Task<ClaimsPrincipal> CreateAsync(IdentityUser user)
    {
        if ((await UserManager.GetRolesAsync(user)).Count == 0)
            await UserManager.AddToRoleAsync(user, "Uye");
        return await base.CreateAsync(user);
    }
}
