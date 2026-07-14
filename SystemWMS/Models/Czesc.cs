using System.ComponentModel.DataAnnotations;

namespace SystemWMS.Models
{
    public class Czesc
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(255)]
        public string Nazwa { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string Sku { get; set; } = string.Empty;

        public int? IloscNaStanie { get; set; }

        public int? MinLevel { get; set; }

        [MaxLength(100)]
        public string? Kategoria { get; set; }

        [MaxLength(255)]
        public string? LokalizacjaMagazyn { get; set; }

        public int? MagazynId { get; set; }

        public Magazyn? Magazyn { get; set; }
    }
}