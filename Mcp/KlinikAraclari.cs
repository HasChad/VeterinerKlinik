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
