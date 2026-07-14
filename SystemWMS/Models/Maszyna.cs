using System.ComponentModel.DataAnnotations;

namespace SystemWMS.Models
{
    public class Maszyna
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(120)]
        public string Nazwa { get; set; } = string.Empty;

        [Required]
        [MaxLength(120)]
        public string Linia { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Priorytet { get; set; } = "Sredni";

        public bool CzyWlaczona { get; set; } = true;

        public int LozyskoBiezace { get; set; }

        public int LozyskoMax { get; set; } = 100;

        public int SilnikBiezace { get; set; }

        public int SilnikMax { get; set; } = 100;

        [MaxLength(300)]
        public string? Notatka { get; set; }

        public byte[]? Zdjecie { get; set; }

        [MaxLength(120)]
        public string? ZdjecieContentType { get; set; }

        public DateTime UtworzonoUtc { get; set; } = DateTime.UtcNow;

        public DateTime ZaktualizowanoUtc { get; set; } = DateTime.UtcNow;
    }
}

