using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Data;

public static class Seed
{
    public static async Task CalistirAsync(IServiceProvider sp)
    {
        var roller = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var rol in new[] { "Admin", "Veteriner", "Uye" })
            if (!await roller.RoleExistsAsync(rol))
                await roller.CreateAsync(new IdentityRole(rol));

        var users = sp.GetRequiredService<UserManager<IdentityUser>>();
        const string email = "b251200378@sakarya.edu.tr";
        if (await users.FindByEmailAsync(email) is null)
        {
            var admin = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var sonuc = await users.CreateAsync(admin, "sau");
            if (sonuc.Succeeded) await users.AddToRoleAsync(admin, "Admin");
        }
    }
}
