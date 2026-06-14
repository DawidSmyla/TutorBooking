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
[Route("Admin/Tutors")]
public class AdminTutorsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _environment;

    public AdminTutorsController(ApplicationDbContext db, IWebHostEnvironment environment)
    {
        _db = db;
        _environment = environment;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var tutors = await _db.Tutors
            .Include(t => t.TutorSubjects).ThenInclude(ts => ts.Subject)
            .OrderBy(t => t.DisplayOrder)
            .ThenBy(t => t.FullName)
            .ToListAsync();

        return View(tutors);
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        var model = new AdminTutorFormViewModel();
        await FillSubjectsAsync(model);
        return View(model);
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminTutorFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await FillSubjectsAsync(model);
            return View(model);
        }

        var nextOrder = (await _db.Tutors.Select(t => (int?)t.DisplayOrder).MaxAsync() ?? 0) + 1;

        var tutor = new Tutor
        {
            FullName = model.FullName,
            PhotoUrl = string.IsNullOrWhiteSpace(model.PhotoUrl) ? "/img/tutors/default.svg" : model.PhotoUrl,
            Bio = model.Bio,
            LongBio = model.LongBio,
            Email = model.Email,
            YearsExperience = 0,
            HourlyRate = model.HourlyRate,
            DisplayOrder = nextOrder,
            IsHidden = model.IsHidden,
            IsActive = !model.IsHidden
        };

        foreach (var subjectId in model.SelectedSubjectIds.Distinct())
        {
            tutor.TutorSubjects.Add(new TutorSubject { Tutor = tutor, SubjectId = subjectId, LevelName = "szkoła podstawowa i średnia" });
        }

        _db.Tutors.Add(tutor);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Korepetytor został dodany.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var tutor = await _db.Tutors
            .Include(t => t.TutorSubjects)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (tutor is null) return NotFound();

        var model = new AdminTutorFormViewModel
        {
            Id = tutor.Id,
            FullName = tutor.FullName,
            PhotoUrl = tutor.PhotoUrl,
            Bio = tutor.Bio,
            LongBio = tutor.LongBio,
            Email = tutor.Email,
            HourlyRate = tutor.HourlyRate,
            IsHidden = tutor.IsHidden,
            SelectedSubjectIds = tutor.TutorSubjects.Select(ts => ts.SubjectId).ToList()
        };

        await FillSubjectsAsync(model);
        await FillDeleteStateAsync(model);
        return View(model);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminTutorFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            await FillSubjectsAsync(model);
            await FillDeleteStateAsync(model);
            return View(model);
        }

        var tutor = await _db.Tutors
            .Include(t => t.TutorSubjects)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (tutor is null) return NotFound();

        tutor.FullName = model.FullName;
        tutor.PhotoUrl = string.IsNullOrWhiteSpace(model.PhotoUrl) ? "/img/tutors/default.svg" : model.PhotoUrl;
        tutor.Bio = model.Bio;
        tutor.LongBio = model.LongBio;
        tutor.Email = model.Email;
        tutor.HourlyRate = model.HourlyRate;
        tutor.IsHidden = model.IsHidden;
        tutor.IsActive = !model.IsHidden;

        tutor.TutorSubjects.Clear();
        foreach (var subjectId in model.SelectedSubjectIds.Distinct())
        {
            tutor.TutorSubjects.Add(new TutorSubject { TutorId = tutor.Id, SubjectId = subjectId, LevelName = "szkoła podstawowa i średnia" });
        }

        if (tutor.IsHidden)
        {
            await DeactivateTutorDependenciesAsync(tutor.Id);
        }

        await _db.SaveChangesAsync();

        TempData["Success"] = "Korepetytor został zaktualizowany.";
        return RedirectToAction(nameof(Index));
    }



    [HttpPost("UploadPhoto")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadPhoto(IFormFile? file)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest("Nie wybrano pliku.");
        }

        const long maxBytes = 20 * 1024 * 1024;
        if (file.Length > maxBytes)
        {
            return BadRequest("Plik może mieć maksymalnie 20 MB.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowedExtensions = new HashSet<string> { ".png", ".jpg", ".jpeg", ".svg", ".webp" };
        if (!allowedExtensions.Contains(extension))
        {
            return BadRequest("Dozwolone formaty to PNG, JPG, JPEG, SVG i WEBP.");
        }

        var contentType = (file.ContentType ?? string.Empty).ToLowerInvariant();
        var allowedContentTypes = new HashSet<string>
        {
            "image/png",
            "image/jpeg",
            "image/svg+xml",
            "image/webp",
            "application/octet-stream"
        };

        if (!allowedContentTypes.Contains(contentType))
        {
            return BadRequest("Nieprawidłowy typ pliku.");
        }

        var uploadRoot = Path.Combine(_environment.WebRootPath, "img", "tutors");
        Directory.CreateDirectory(uploadRoot);

        var safeExtension = extension == ".jpeg" ? ".jpg" : extension;
        var fileName = $"{Guid.NewGuid():N}{safeExtension}";
        var fullPath = Path.Combine(uploadRoot, fileName);

        await using (var stream = System.IO.File.Create(fullPath))
        {
            await file.CopyToAsync(stream);
        }

        return Json(new { path = $"/img/tutors/{fileName}" });
    }

    [HttpPost("Move/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Move(int id, string direction)
    {
        var ordered = await _db.Tutors
            .OrderBy(t => t.DisplayOrder)
            .ThenBy(t => t.FullName)
            .ToListAsync();

        var index = ordered.FindIndex(t => t.Id == id);
        if (index < 0) return NotFound();

        var targetIndex = direction == "up" ? index - 1 : direction == "down" ? index + 1 : index;
        if (targetIndex < 0 || targetIndex >= ordered.Count)
        {
            return RedirectToAction(nameof(Index));
        }

        (ordered[index].DisplayOrder, ordered[targetIndex].DisplayOrder) =
            (ordered[targetIndex].DisplayOrder, ordered[index].DisplayOrder);

        await _db.SaveChangesAsync();
        await NormalizeOrdersAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var tutor = await _db.Tutors
            .Include(t => t.TutorSubjects)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (tutor is null) return NotFound();

        if (!await CanDeleteAsync(id))
        {
            TempData["Error"] = "Nie można trwale usunąć korepetytora, ponieważ są z nim powiązane usługi lub terminy.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        _db.TutorSubjects.RemoveRange(tutor.TutorSubjects);
        _db.Tutors.Remove(tutor);
        await _db.SaveChangesAsync();
        await NormalizeOrdersAsync();

        TempData["Success"] = "Korepetytor został trwale usunięty.";
        return RedirectToAction(nameof(Index));
    }

    private async Task FillSubjectsAsync(AdminTutorFormViewModel model)
    {
        model.Subjects = await _db.Subjects
            .Where(s => !s.IsHidden)
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = s.Name,
                Selected = model.SelectedSubjectIds.Contains(s.Id)
            })
            .ToListAsync();
    }

    private async Task DeactivateTutorDependenciesAsync(int tutorId)
    {
        var affectedServices = await _db.Services
            .Where(s => s.TutorId == tutorId)
            .ToListAsync();

        foreach (var service in affectedServices)
        {
            service.IsActive = false;
        }

        var affectedTerms = await _db.TutorAvailabilities
            .Where(a => a.TutorId == tutorId)
            .ToListAsync();

        foreach (var term in affectedTerms)
        {
            term.IsActive = false;
        }
    }

    private async Task FillDeleteStateAsync(AdminTutorFormViewModel model)
    {
        model.CanDelete = await CanDeleteAsync(model.Id);
        model.DeleteBlockedReason = model.CanDelete
            ? null
            : "Nie można trwale usunąć korepetytora, ponieważ są z nim powiązane usługi lub terminy.";
    }

    private async Task<bool> CanDeleteAsync(int id)
    {
        var hasServices = await _db.Services.AnyAsync(s => s.TutorId == id);
        var hasTerms = await _db.TutorAvailabilities.AnyAsync(a => a.TutorId == id);
        return !hasServices && !hasTerms;
    }

    private async Task NormalizeOrdersAsync()
    {
        var tutors = await _db.Tutors.OrderBy(t => t.DisplayOrder).ThenBy(t => t.FullName).ToListAsync();
        for (var i = 0; i < tutors.Count; i++)
        {
            tutors[i].DisplayOrder = i + 1;
        }

        await _db.SaveChangesAsync();
    }
}
