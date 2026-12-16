using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Models;

public class Hizmet
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Ad { get; set; } = "";
    [Range(5, 480)] public int SureDakika { get; set; }
    [Range(0, 100000)] public decimal Ucret { get; set; }
    public List<Veteriner> Veterinerler { get; set; } = [];
}

public class Veteriner
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string AdSoyad { get; set; } = "";
    [Required, StringLength(200)] public string Uzmanlik { get; set; } = "";
    public string? KullaniciId { get; set; }
    public IdentityUser? Kullanici { get; set; }
    public List<Hizmet> Hizmetler { get; set; } = [];
    public List<Musaitlik> Musaitlikler { get; set; } = [];
}

// Klinik calisma saatleri disina musaitlik girilmemeli
public class Musaitlik
{
    public int Id { get; set; }
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }
    public DayOfWeek Gun { get; set; }
    public TimeOnly Baslangic { get; set; }
    public TimeOnly Bitis { get; set; }
}

public class EvcilHayvan
{
    public int Id { get; set; }
    [Required, StringLength(50)] public string Ad { get; set; } = "";
    [Required, StringLength(50)] public string Tur { get; set; } = "";
    [Required, StringLength(50)] public string Irk { get; set; } = "";
    [DataType(DataType.Date)] public DateOnly DogumTarihi { get; set; }
    [Range(0.01, 1000)] public double Kilo { get; set; }
    public string SahipId { get; set; } = "";
    public IdentityUser? Sahip { get; set; }
    public List<AsiKaydi> Asilar { get; set; } = [];
}

public class AsiKaydi
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }
    [Required, StringLength(100)] public string AsiAdi { get; set; } = "";
    public DateOnly YapildigiTarih { get; set; }
    public DateOnly? SonrakiDozTarihi { get; set; }
}

public enum RandevuDurumu { Bekliyor, Onaylandi, Reddedildi, Tamamlandi, Iptal }

public class Randevu
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }
    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }
    public DateTime Baslangic { get; set; }
    public int SureDakika { get; set; }   // randevu anindaki sure ve ucret
    public decimal Ucret { get; set; }
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;
    [StringLength(2000)] public string? MuayeneNotu { get; set; }
}
