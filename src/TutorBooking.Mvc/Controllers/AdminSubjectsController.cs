using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Mvc.Constants;
using TutorBooking.Mvc.Data;
using TutorBooking.Mvc.Models;
using TutorBooking.Mvc.ViewModels;

namespace TutorBooking.Mvc.Controllers;

[Authorize(Roles = AppRoles.Admin)]
[Route("Admin/Subjects")]
public class AdminSubjectsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _environment;

    public AdminSubjectsController(ApplicationDbContext db, IWebHostEnvironment environment)
    {
        _db = db;
        _environment = environment;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var subjects = await _db.Subjects
            .Include(s => s.TutorSubjects).ThenInclude(ts => ts.Tutor)
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.Name)
            .ToListAsync();

        return View(subjects);
    }

    [HttpGet("Create")]
    public IActionResult Create()
    {
        return View(new AdminSubjectFormViewModel { CanDelete = false });
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminSubjectFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var nextOrder = (await _db.Subjects.Select(s => (int?)s.DisplayOrder).MaxAsync() ?? 0) + 1;

        var subject = new Subject
        {
            Name = model.Name,
            Description = model.Description,
            LongDescription = model.LongDescription,
            IconCss = model.IconCss,
            SymbolType = model.SymbolType,
            SymbolImagePath = model.SymbolImagePath,
            DisplayOrder = nextOrder,
            IsHidden = model.IsHidden
        };

        _db.Subjects.Add(subject);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Przedmiot został dodany.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var subject = await _db.Subjects.FindAsync(id);
        if (subject is null) return NotFound();

        var model = new AdminSubjectFormViewModel
        {
            Id = subject.Id,
            Name = subject.Name,
            Description = subject.Description,
            LongDescription = subject.LongDescription,
            IconCss = subject.IconCss,
            SymbolType = subject.SymbolType,
            SymbolImagePath = subject.SymbolImagePath,
            IsHidden = subject.IsHidden
        };

        await FillDeleteStateAsync(model);
        return View(model);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminSubjectFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            await FillDeleteStateAsync(model);
            return View(model);
        }

        var subject = await _db.Subjects.FindAsync(id);
        if (subject is null) return NotFound();

        subject.Name = model.Name;
        subject.Description = model.Description;
        subject.LongDescription = model.LongDescription;
        subject.IconCss = model.IconCss;
        subject.SymbolType = model.SymbolType;
        subject.SymbolImagePath = model.SymbolImagePath;
        subject.IsHidden = model.IsHidden;

        if (subject.IsHidden)
        {
            await DeactivateSubjectDependenciesAsync(subject.Id);
        }

        await _db.SaveChangesAsync();

        TempData["Success"] = "Przedmiot został zaktualizowany.";
        return RedirectToAction(nameof(Index));
    }


    [HttpPost("UploadSymbol")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadSymbol(IFormFile? file)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { message = "Nie wybrano pliku." });
        }

        var allowedExtensions = new[] { ".png", ".jpg", ".jpeg", ".svg", ".ico" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(extension))
        {
            return BadRequest(new { message = "Dozwolone są pliki PNG, JPG, SVG oraz ICO." });
        }

        if (file.Length > 512 * 1024)
        {
            return BadRequest(new { message = "Plik symbolu może mieć maksymalnie 512 KB." });
        }

        var directory = Path.Combine(_environment.WebRootPath, "img", "subjects");
        Directory.CreateDirectory(directory);

        var fileName = $"subject-{Guid.NewGuid():N}{extension}";
        var physicalPath = Path.Combine(directory, fileName);

        await using (var stream = System.IO.File.Create(physicalPath))
        {
            await file.CopyToAsync(stream);
        }

        var publicPath = $"/img/subjects/{fileName}";
        return Json(new { path = publicPath });
    }

    [HttpPost("Move/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Move(int id, string direction)
    {
        var ordered = await _db.Subjects
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.Name)
            .ToListAsync();

        var index = ordered.FindIndex(s => s.Id == id);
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
        var subject = await _db.Subjects
            .Include(s => s.TutorSubjects)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (subject is null) return NotFound();

        if (!await CanDeleteAsync(id))
        {
            TempData["Error"] = "Nie można trwale usunąć przedmiotu, ponieważ są z nim powiązane usługi lub terminy.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        _db.TutorSubjects.RemoveRange(subject.TutorSubjects);
        _db.Subjects.Remove(subject);
        await _db.SaveChangesAsync();
        await NormalizeOrdersAsync();

        TempData["Success"] = "Przedmiot został trwale usunięty.";
        return RedirectToAction(nameof(Index));
    }

    private async Task DeactivateSubjectDependenciesAsync(int subjectId)
    {
        var affectedServices = await _db.Services
            .Where(s => s.SubjectId == subjectId)
            .ToListAsync();

        foreach (var service in affectedServices)
        {
            service.IsActive = false;
        }

        var affectedTerms = await _db.TutorAvailabilities
            .Where(a => a.Service.SubjectId == subjectId)
            .ToListAsync();

        foreach (var term in affectedTerms)
        {
            term.IsActive = false;
        }
    }

    private async Task FillDeleteStateAsync(AdminSubjectFormViewModel model)
    {
        model.CanDelete = await CanDeleteAsync(model.Id);
        model.DeleteBlockedReason = model.CanDelete
            ? null
            : "Nie można trwale usunąć przedmiotu, ponieważ są z nim powiązane usługi lub terminy.";
    }

    private async Task<bool> CanDeleteAsync(int id)
    {
        var hasServices = await _db.Services.AnyAsync(s => s.SubjectId == id);
        var hasTerms = await _db.TutorAvailabilities.AnyAsync(a => a.Service.SubjectId == id);
        return !hasServices && !hasTerms;
    }

    private async Task NormalizeOrdersAsync()
    {
        var subjects = await _db.Subjects.OrderBy(s => s.DisplayOrder).ThenBy(s => s.Name).ToListAsync();
        for (var i = 0; i < subjects.Count; i++)
        {
            subjects[i].DisplayOrder = i + 1;
        }

        await _db.SaveChangesAsync();
    }
}
