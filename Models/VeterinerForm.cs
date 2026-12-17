using System.ComponentModel.DataAnnotations;
namespace VeterinerKlinik.Models;

public class VeterinerForm
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string AdSoyad { get; set; } = "";
    [Required, StringLength(200)] public string Uzmanlik { get; set; } = "";
    [EmailAddress] public string? Email { get; set; }
    [StringLength(100, MinimumLength = 6)] public string? Sifre { get; set; }
    public List<int> HizmetIds { get; set; } = [];
}
