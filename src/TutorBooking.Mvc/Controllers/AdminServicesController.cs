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
[Route("Admin/Services")]
public class AdminServicesController : Controller
{
    private readonly ApplicationDbContext _db;

    public AdminServicesController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int? subjectId, int? tutorId, string? active)
    {
        var query = _db.Services
            .Include(s => s.Subject)
            .Include(s => s.Tutor)
            .AsQueryable();

        if (subjectId.HasValue) query = query.Where(s => s.SubjectId == subjectId);
        if (tutorId.HasValue) query = query.Where(s => s.TutorId == tutorId);
        if (active == "true") query = query.Where(s => s.IsActive);
        if (active == "false") query = query.Where(s => !s.IsActive);

        var services = await query
            .OrderBy(s => s.Subject.DisplayOrder)
            .ThenBy(s => s.Subject.Name)
            .ThenBy(s => s.Tutor.DisplayOrder)
            .ThenBy(s => s.Tutor.FullName)
            .ToListAsync();

        ViewBag.SubjectId = subjectId;
        ViewBag.TutorId = tutorId;
        ViewBag.Active = active;
        ViewBag.Subjects = await _db.Subjects.OrderBy(s => s.Name).ToListAsync();
        ViewBag.Tutors = await _db.Tutors.OrderBy(t => t.FullName).ToListAsync();

        return View(services);
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        var model = new AdminServiceFormViewModel();
        await FillDictionariesAsync(model);
        return View(model);
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminServiceFormViewModel model)
    {
        await ValidateActiveDependenciesAsync(model);

        if (!ModelState.IsValid)
        {
            await FillDictionariesAsync(model);
            return View(model);
        }

        var canBeActive = await CanServiceBeActiveAsync(model.TutorId, model.SubjectId);
        var service = new Service
        {
            Name = model.Name,
            Description = model.Description,
            Price = model.Price,
            DurationMinutes = model.DurationMinutes,
            TutorId = model.TutorId,
            SubjectId = model.SubjectId,
            IsActive = model.IsActive && canBeActive,
            CreatedAt = DateTime.UtcNow
        };

        _db.Services.Add(service);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Usługa została dodana.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _db.Services
            .Include(s => s.Tutor)
            .Include(s => s.Subject)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service is null) return NotFound();

        var model = new AdminServiceFormViewModel
        {
            Id = service.Id,
            Name = service.Name,
            Description = service.Description,
            Price = service.Price,
            DurationMinutes = service.DurationMinutes,
            TutorId = service.TutorId,
            SubjectId = service.SubjectId,
            IsActive = service.IsActive
        };

        await FillDictionariesAsync(model);
        return View(model);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminServiceFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        await ValidateActiveDependenciesAsync(model);

        if (!ModelState.IsValid)
        {
            await FillDictionariesAsync(model);
            return View(model);
        }

        var service = await _db.Services.FindAsync(id);
        if (service is null) return NotFound();

        var canBeActive = await CanServiceBeActiveAsync(model.TutorId, model.SubjectId);

        service.Name = model.Name;
        service.Description = model.Description;
        service.Price = model.Price;
        service.DurationMinutes = model.DurationMinutes;
        service.TutorId = model.TutorId;
        service.SubjectId = model.SubjectId;
        service.IsActive = model.IsActive && canBeActive;

        if (!service.IsActive)
        {
            var terms = await _db.TutorAvailabilities.Where(a => a.ServiceId == service.Id).ToListAsync();
            foreach (var term in terms) term.IsActive = false;
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "Usługa została zaktualizowana.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Delete/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _db.Services
            .Include(s => s.Subject)
            .Include(s => s.Tutor)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service is null) return NotFound();

        return View(service);
    }

    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var service = await _db.Services
            .Include(s => s.Reservations)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service is null) return NotFound();

        if (service.Reservations.Any())
        {
            service.IsActive = false;
            var terms = await _db.TutorAvailabilities.Where(a => a.ServiceId == service.Id).ToListAsync();
            foreach (var term in terms) term.IsActive = false;
            TempData["Success"] = "Usługa ma rezerwacje, więc została dezaktywowana.";
        }
        else
        {
            _db.Services.Remove(service);
            TempData["Success"] = "Usługa została usunięta.";
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task FillDictionariesAsync(AdminServiceFormViewModel model)
    {
        var tutors = await _db.Tutors
            .OrderBy(t => t.FullName)
            .ToListAsync();

        model.Tutors = tutors
            .Select(t => new SelectListItem
            {
                Value = t.Id.ToString(),
                Text = t.IsHidden ? $"{t.FullName} — ukryty" : t.FullName,
                Selected = t.Id == model.TutorId,
                Disabled = t.IsHidden
            })
            .ToList();

        var subjects = await _db.Subjects
            .OrderBy(s => s.Name)
            .ToListAsync();

        model.Subjects = subjects
            .Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = s.IsHidden ? $"{s.Name} — ukryty" : s.Name,
                Selected = s.Id == model.SubjectId,
                Disabled = s.IsHidden
            })
            .ToList();

        if (model.TutorId > 0 && model.SubjectId > 0)
        {
            var canBeActive = await CanServiceBeActiveAsync(model.TutorId, model.SubjectId);
            model.IsActiveBlocked = !canBeActive;
            model.ActiveBlockedReason = canBeActive ? null : "Nie można oznaczyć wpisu jako aktywny, ponieważ korepetytor i/lub przedmiot ma status Ukryty.";
            if (!canBeActive) model.IsActive = false;
        }
    }

    private async Task ValidateActiveDependenciesAsync(AdminServiceFormViewModel model)
    {
        if (model.IsActive && !await CanServiceBeActiveAsync(model.TutorId, model.SubjectId))
        {
            ModelState.AddModelError(nameof(model.IsActive), "Nie można oznaczyć usługi jako aktywnej, ponieważ korepetytor i/lub przedmiot ma status Ukryty.");
        }
    }

    private async Task<bool> CanServiceBeActiveAsync(int tutorId, int subjectId)
    {
        var tutorVisible = await _db.Tutors.AnyAsync(t => t.Id == tutorId && !t.IsHidden && t.IsActive);
        var subjectVisible = await _db.Subjects.AnyAsync(s => s.Id == subjectId && !s.IsHidden);
        return tutorVisible && subjectVisible;
    }
}
