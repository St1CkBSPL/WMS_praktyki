using System.ComponentModel.DataAnnotations;

namespace SystemWMS.Models
{
    public class Magazyn
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Nazwa { get; set; } = string.Empty;

        public ICollection<Czesc> Czesci { get; set; } = new List<Czesc>();
    }
}
