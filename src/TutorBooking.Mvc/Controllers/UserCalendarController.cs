using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Mvc.Constants;
using TutorBooking.Mvc.Data;
using TutorBooking.Mvc.Models;
using TutorBooking.Mvc.ViewModels;

namespace TutorBooking.Mvc.Controllers;

[Authorize(Roles = AppRoles.User)]
public class UserCalendarController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public UserCalendarController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet("/UserCalendar")]
    public async Task<IActionResult> Index(string calendarMode = "workweek", DateTime? weekStart = null, int? subjectId = null, int? tutorId = null)
    {
        var normalizedMode = NormalizeCalendarMode(calendarMode);
        var normalizedDate = NormalizeCalendarDate(weekStart ?? DateTime.Today, normalizedMode);

        var model = new UserCalendarViewModel
        {
            SubjectId = subjectId,
            TutorId = tutorId,
            CalendarMode = normalizedMode,
            WeekStart = normalizedDate,
            Subjects = await _db.Subjects
                .Where(s => !s.IsHidden)
                .OrderBy(s => s.Name)
                .Select(s => new SelectListItem { Value = s.Id.ToString(), Text = s.Name, Selected = subjectId == s.Id })
                .ToListAsync(),
            Tutors = await _db.Tutors
                .Where(t => t.IsActive && !t.IsHidden)
                .OrderBy(t => t.FullName)
                .Select(t => new SelectListItem { Value = t.Id.ToString(), Text = t.FullName, Selected = tutorId == t.Id })
                .ToListAsync()
        };

        return View(model);
    }

    [HttpGet("/UserCalendar/Events")]
    public async Task<IActionResult> Events(DateTime? start, DateTime? end, DateTime? weekStart, string calendarMode = "workweek", int? subjectId = null, int? tutorId = null)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var minBookableStart = DateTime.Now.AddMinutes(180);
        var mode = NormalizeCalendarMode(calendarMode);
        var baseDate = weekStart ?? DateTime.Today;
        var normalizedStart = mode == "day" ? baseDate.Date : StartOfWeek(baseDate);
        var from = start ?? normalizedStart;
        var to = end ?? mode switch
        {
            "day" => normalizedStart.AddDays(1),
            "week" => normalizedStart.AddDays(7),
            "weekend" => normalizedStart.AddDays(7),
            _ => normalizedStart.AddDays(5)
        };

        var query = _db.TutorAvailabilities
            .Include(a => a.Service).ThenInclude(s => s.Subject)
            .Include(a => a.Service).ThenInclude(s => s.Tutor)
            .Include(a => a.Reservations)
            .Where(a =>
                a.StartAt >= from &&
                a.StartAt < to &&
                a.Service.IsActive &&
                !a.Service.Subject.IsHidden &&
                !a.Service.Tutor.IsHidden);

        if (subjectId.HasValue)
        {
            query = query.Where(a => a.Service.SubjectId == subjectId);
        }

        if (tutorId.HasValue)
        {
            query = query.Where(a => a.Service.TutorId == tutorId);
        }

        var events = await query
            .OrderBy(a => a.StartAt)
            .ToListAsync();

        var result = events.Select(a =>
        {
            var ownReservation = a.Reservations
                .Where(r => r.UserId == user.Id && r.Status != ReservationStatus.Cancelled && r.Status != ReservationStatus.Rejected)
                .OrderByDescending(r => r.CreatedAt)
                .FirstOrDefault();

            var isMine = ownReservation is not null;
            var isBookable = !isMine && a.IsActive && !a.IsBooked && a.StartAt > minBookableStart;

            return new
            {
                a.Id,
                a.ServiceId,
                Title = a.Service.Subject.Name + " — " + a.Service.Tutor.FullName,
                ServiceName = a.Service.Name,
                SubjectName = a.Service.Subject.Name,
                TutorName = a.Service.Tutor.FullName,
                Price = a.Service.Price,
                a.StartAt,
                a.EndAt,
                IsMine = isMine,
                IsBooked = a.IsBooked,
                IsActive = a.IsActive,
                CanReserve = isBookable,
                StatusText = isMine ? "Mój termin" : isBookable ? "Wolny" : "Niedostępny",
                IsUserCalendar = true
            };
        });

        return Json(result);
    }


    private static string NormalizeCalendarMode(string? mode)
    {
        return mode?.ToLowerInvariant() switch
        {
            "week" => "week",
            "weekend" => "weekend",
            "day" => "day",
            _ => "workweek"
        };
    }

    private static DateTime NormalizeCalendarDate(DateTime date, string mode)
    {
        return mode == "day" ? date.Date : StartOfWeek(date);
    }

    private static DateTime StartOfWeek(DateTime date)
    {
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return date.Date.AddDays(-diff);
    }

}
