using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Mvc.Constants;
using TutorBooking.Mvc.Data;
using TutorBooking.Mvc.Models;
using TutorBooking.Mvc.ViewModels;

namespace TutorBooking.Mvc.Controllers;

[Authorize(Roles = AppRoles.Admin)]
[Route("Admin/Terms")]
public class AdminAvailabilitiesController : Controller
{
    private readonly ApplicationDbContext _db;

    public AdminAvailabilitiesController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string view = "list", string calendarMode = "workweek", DateTime? weekStart = null, int? subjectId = null, int? tutorId = null, DateTime? dateFrom = null, DateTime? dateTo = null)
    {
        ViewBag.View = view == "calendar" ? "calendar" : "list";
        ViewBag.CalendarMode = NormalizeCalendarMode(calendarMode);
        ViewBag.WeekStart = NormalizeCalendarDate(weekStart ?? DateTime.Today, ViewBag.CalendarMode);
        ViewBag.SubjectId = subjectId;
        ViewBag.TutorId = tutorId;
        ViewBag.DateFrom = dateFrom?.ToString("yyyy-MM-dd");
        ViewBag.DateTo = dateTo?.ToString("yyyy-MM-dd");

        ViewBag.Subjects = await _db.Subjects
            .Where(s => !s.IsHidden)
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem { Value = s.Id.ToString(), Text = s.Name, Selected = subjectId == s.Id })
            .ToListAsync();

        ViewBag.Tutors = await _db.Tutors
            .Where(t => t.IsActive && !t.IsHidden)
            .OrderBy(t => t.FullName)
            .Select(t => new SelectListItem { Value = t.Id.ToString(), Text = t.FullName, Selected = tutorId == t.Id })
            .ToListAsync();

        var query = _db.TutorAvailabilities
            .Include(a => a.Service).ThenInclude(s => s.Subject)
            .Include(a => a.Service).ThenInclude(s => s.Tutor)
            .AsQueryable();

        if (subjectId.HasValue)
        {
            query = query.Where(a => a.Service.SubjectId == subjectId.Value);
        }

        if (tutorId.HasValue)
        {
            query = query.Where(a => a.TutorId == tutorId.Value);
        }

        if (dateFrom.HasValue)
        {
            query = query.Where(a => a.StartAt >= dateFrom.Value.Date);
        }

        if (dateTo.HasValue)
        {
            var inclusiveEnd = dateTo.Value.Date.AddDays(1);
            query = query.Where(a => a.StartAt < inclusiveEnd);
        }

        var terms = await query
            .OrderBy(a => a.StartAt)
            .ToListAsync();

        return View(terms);
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        var model = new AvailabilityFormViewModel();
        await FillServicesAsync(model);
        return View(model);
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AvailabilityFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await FillServicesAsync(model);
            return View(model);
        }

        var service = await _db.Services.Include(s => s.Subject).Include(s => s.Tutor).FirstOrDefaultAsync(s => s.Id == model.ServiceId && s.IsActive && !s.Subject.IsHidden && !s.Tutor.IsHidden && s.Tutor.IsActive);
        if (service is null)
        {
            ModelState.AddModelError(nameof(model.ServiceId), "Wybrana usługa nie istnieje lub jest nieaktywna.");
            await FillServicesAsync(model);
            return View(model);
        }

        var overlaps = await _db.TutorAvailabilities.AnyAsync(a =>
            a.TutorId == service.TutorId &&
            a.IsActive &&
            a.StartAt < model.EndAt &&
            model.StartAt < a.EndAt);

        if (overlaps)
        {
            ModelState.AddModelError(nameof(model.StartAt), "Ten korepetytor ma już termin nachodzący na podany zakres.");
            await FillServicesAsync(model);
            return View(model);
        }

        _db.TutorAvailabilities.Add(new TutorAvailability
        {
            ServiceId = service.Id,
            TutorId = service.TutorId,
            StartAt = model.StartAt,
            EndAt = model.EndAt,
            IsActive = model.IsActive,
            IsBooked = false
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = "Termin został dodany.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var term = await _db.TutorAvailabilities.FindAsync(id);
        if (term is null)
        {
            return NotFound();
        }

        if (term.IsBooked)
        {
            TempData["Error"] = "Nie edytuj zajętego terminu. Najpierw obsłuż powiązaną rezerwację.";
            return RedirectToAction(nameof(Index));
        }

        var model = new AvailabilityFormViewModel
        {
            Id = term.Id,
            ServiceId = term.ServiceId,
            StartAt = term.StartAt,
            EndAt = term.EndAt,
            IsActive = term.IsActive
        };

        await FillServicesAsync(model);
        return View(model);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AvailabilityFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var term = await _db.TutorAvailabilities.FindAsync(id);
        if (term is null)
        {
            return NotFound();
        }

        if (term.IsBooked)
        {
            TempData["Error"] = "Nie można zmienić zajętego terminu.";
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid)
        {
            await FillServicesAsync(model);
            return View(model);
        }

        var service = await _db.Services.Include(s => s.Subject).Include(s => s.Tutor).FirstOrDefaultAsync(s => s.Id == model.ServiceId && s.IsActive && !s.Subject.IsHidden && !s.Tutor.IsHidden && s.Tutor.IsActive);
        if (service is null)
        {
            ModelState.AddModelError(nameof(model.ServiceId), "Wybrana usługa nie istnieje lub jest nieaktywna.");
            await FillServicesAsync(model);
            return View(model);
        }

        var overlaps = await _db.TutorAvailabilities.AnyAsync(a =>
            a.Id != term.Id &&
            a.TutorId == service.TutorId &&
            a.IsActive &&
            a.StartAt < model.EndAt &&
            model.StartAt < a.EndAt);

        if (overlaps)
        {
            ModelState.AddModelError(nameof(model.StartAt), "Ten korepetytor ma już termin nachodzący na podany zakres.");
            await FillServicesAsync(model);
            return View(model);
        }

        term.ServiceId = service.Id;
        term.TutorId = service.TutorId;
        term.StartAt = model.StartAt;
        term.EndAt = model.EndAt;
        term.IsActive = model.IsActive;

        await _db.SaveChangesAsync();
        TempData["Success"] = "Termin został zaktualizowany.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Delete/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var term = await _db.TutorAvailabilities
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (term is null)
        {
            return NotFound();
        }

        return View(term);
    }

    [HttpPost("Delete/{id:int}")]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var term = await _db.TutorAvailabilities.FindAsync(id);
        if (term is null)
        {
            return NotFound();
        }

        if (term.IsBooked)
        {
            term.IsActive = false;
            TempData["Success"] = "Zajęty termin został dezaktywowany.";
        }
        else
        {
            _db.TutorAvailabilities.Remove(term);
            TempData["Success"] = "Termin został usunięty.";
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task FillServicesAsync(AvailabilityFormViewModel model)
    {
        model.Services = await _db.Services
            .Include(s => s.Subject)
            .Include(s => s.Tutor)
            .Where(s => s.IsActive && !s.Subject.IsHidden && !s.Tutor.IsHidden && s.Tutor.IsActive)
            .OrderBy(s => s.Subject.Name)
            .ThenBy(s => s.Tutor.FullName)
            .Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = $"{s.Subject.Name} — {s.Tutor.FullName} ({s.DurationMinutes} min)",
                Selected = model.ServiceId == s.Id
            })
            .ToListAsync();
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
