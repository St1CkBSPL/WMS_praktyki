using System.ComponentModel.DataAnnotations;

namespace SystemWMS.Models
{
    public class RuchMagazynowy
    {
        [Key]
        public int Id { get; set; }

        public int CzescId { get; set; }

        [Required]
        [MaxLength(255)]
        public string NazwaCzesci { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string TypRuchu { get; set; } = string.Empty; // "Przyjecie" / "Wydanie"

        public int Ilosc { get; set; }

        public int IloscPrzed { get; set; }

        public int IloscPo { get; set; }

        public DateTime DataUtc { get; set; } = DateTime.UtcNow;

        [MaxLength(250)]
        public string? Uwagi { get; set; }
    }
}
