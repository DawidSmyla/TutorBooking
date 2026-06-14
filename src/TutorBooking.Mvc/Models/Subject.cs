using System.ComponentModel.DataAnnotations;

namespace TutorBooking.Mvc.Models;

public class Subject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Nazwa przedmiotu jest wymagana.")]
    [StringLength(80, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Opis krótki przedmiotu jest wymagany.")]
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Opis długi przedmiotu jest wymagany.")]
    [StringLength(1200)]
    public string LongDescription { get; set; } = string.Empty;

    [StringLength(80)]
    public string IconCss { get; set; } = "📘";

    [StringLength(20)]
    public string SymbolType { get; set; } = "emoji";

    [StringLength(500)]
    public string? SymbolImagePath { get; set; }

    public int DisplayOrder { get; set; }

    public bool IsHidden { get; set; }

    public ICollection<TutorSubject> TutorSubjects { get; set; } = new List<TutorSubject>();
    public ICollection<Service> Services { get; set; } = new List<Service>();
}
