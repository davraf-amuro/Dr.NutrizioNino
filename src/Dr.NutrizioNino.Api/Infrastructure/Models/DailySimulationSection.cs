using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Dr.NutrizioNino.Api.Models;

public class DailySimulationSection
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = null!;

    [Column(TypeName = "int")]
    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Orario di inizio (ora locale) per dedurre la sezione di un pasto; null = mai dedotta.</summary>
    public TimeOnly? StartTime { get; set; }

    public virtual ICollection<DailySimulationEntry> Entries { get; set; } = [];
}
