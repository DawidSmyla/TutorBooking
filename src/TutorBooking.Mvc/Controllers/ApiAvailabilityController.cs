using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Mvc.Constants;
using TutorBooking.Mvc.Data;

namespace TutorBooking.Mvc.Controllers;

[ApiController]
[Route("api/availability")]
public class ApiAvailabilityController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public ApiAvailabilityController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("service/{serviceId:int}")]
    public async Task<IActionResult> GetAvailableSlots(int serviceId)
    {
        var now = DateTime.Now;
        var slots = await _db.TutorAvailabilities
            .Include(a => a.Service).ThenInclude(s => s.Subject)
            .Include(a => a.Service).ThenInclude(s => s.Tutor)
            .Where(a => a.ServiceId == serviceId &&
                        a.IsActive &&
                        !a.IsBooked &&
                        a.StartAt > now &&
                        a.Service.IsActive &&
                        !a.Service.Subject.IsHidden &&
                        !a.Service.Tutor.IsHidden)
            .OrderBy(a => a.StartAt)
            .Select(a => new
            {
                a.Id,
                a.ServiceId,
                a.StartAt,
                a.EndAt
            })
            .ToListAsync();

        return Ok(slots);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet("/api/admin/calendar")]
    public async Task<IActionResult> GetAdminCalendar(DateTime? weekStart, int? tutorId = null, int? subjectId = null, string calendarMode = "workweek")
    {
        var mode = NormalizeCalendarMode(calendarMode);
        var baseDate = weekStart ?? DateTime.Today;
        var start = mode == "day" ? baseDate.Date : StartOfWeek(baseDate);
        var end = mode switch
        {
            "day" => start.AddDays(1),
            "week" => start.AddDays(7),
            "weekend" => start.AddDays(7),
            _ => start.AddDays(5)
        };

        var query = _db.TutorAvailabilities
            .Include(a => a.Service).ThenInclude(s => s.Subject)
            .Include(a => a.Service).ThenInclude(s => s.Tutor)
            .Where(a => a.StartAt >= start && a.StartAt < end);

        if (tutorId.HasValue)
        {
            query = query.Where(a => a.TutorId == tutorId.Value);
        }

        if (subjectId.HasValue)
        {
            query = query.Where(a => a.Service.SubjectId == subjectId.Value);
        }

        var events = await query
            .OrderBy(a => a.StartAt)
            .Select(a => new
            {
                a.Id,
                a.ServiceId,
                Title = a.Service.Subject.Name + " — " + a.Service.Tutor.FullName,
                ServiceName = a.Service.Name,
                a.StartAt,
                a.EndAt,
                a.IsBooked,
                a.IsActive,
                CanReserve = a.IsActive && !a.IsBooked && a.Service.IsActive && !a.Service.Subject.IsHidden && !a.Service.Tutor.IsHidden,
                ReserveUrl = "/Admin/Reservations/Create?serviceId=" + a.ServiceId + "&availabilityId=" + a.Id,
                EditUrl = "/Admin/Terms/Edit/" + a.Id,
                DeleteUrl = "/Admin/Terms/Delete/" + a.Id
            })
            .ToListAsync();

        return Ok(events);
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

    private static DateTime StartOfWeek(DateTime date)
    {
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return date.Date.AddDays(-diff);
    }
}
