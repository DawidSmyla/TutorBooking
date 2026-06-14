using System.ComponentModel.DataAnnotations;

namespace TutorBooking.Mvc.Models;

public class TutorSubject
{
    public int TutorId { get; set; }
    public Tutor Tutor { get; set; } = default!;

    public int SubjectId { get; set; }
    public Subject Subject { get; set; } = default!;

    [StringLength(80)]
    public string LevelName { get; set; } = "Szkoła podstawowa / średnia";
}
