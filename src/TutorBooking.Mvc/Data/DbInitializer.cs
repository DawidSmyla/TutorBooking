using System.Data.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Mvc.Constants;
using TutorBooking.Mvc.Models;

namespace TutorBooking.Mvc.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        var db = provider.GetRequiredService<ApplicationDbContext>();

        await db.Database.MigrateAsync();
        await EnsureCompatibilityColumnsAsync(db);

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = provider.GetRequiredService<IConfiguration>();

        foreach (var role in new[] { AppRoles.Admin, AppRoles.User })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        await EnsureUserAsync(userManager,
            configuration["SeedUsers:AdminEmail"] ?? "administrator@tutors.local",
            configuration["SeedUsers:AdminPassword"] ?? "Administrator123!",
            "Administrator Systemu",
            AppRoles.Admin);

        // Stare konto z pierwszych paczek zostawiamy jako alias administracyjny,
        // żeby osoby z utworzoną wcześniej bazą nie straciły dostępu.
        await EnsureUserAsync(userManager,
            "admin@tutors.local",
            "Admin123!",
            "Administrator Systemu",
            AppRoles.Admin);

        await EnsureUserAsync(userManager,
            configuration["SeedUsers:UserEmail"] ?? "user@tutors.local",
            configuration["SeedUsers:UserPassword"] ?? "User123!",
            "Jan Testowy",
            AppRoles.User);

        await EnsureCatalogSeedAsync(db);
        await EnsureServiceSeedAsync(db);
        await EnsureAvailabilitySeedAsync(db);
        await EnsureReservationSeedAsync(db, userManager);
    }

    private static async Task EnsureCatalogSeedAsync(ApplicationDbContext db)
    {
        var subjectSeeds = new[]
        {
            new SubjectSeed("Fizyka", "⚛", "Mechanika, prąd, optyka i zadania egzaminacyjne.", "Korepetycje z fizyki dla szkoły podstawowej i średniej: mechanika, elektryczność, optyka oraz zadania maturalne.", 1),
            new SubjectSeed("Matematyka", "∑", "Algebra, geometria, funkcje i przygotowanie do matury.", "Matematyka krok po kroku: algebra, geometria, funkcje, trygonometria i arkusze egzaminacyjne bez zbędnego stresu.", 2, "image", "/img/subjects/matematyka.png"),
            new SubjectSeed("Język Angielski", "GB", "Konwersacje, gramatyka, egzaminy i matura.", "Angielski dla uczniów od podstaw do matury: rozmowa, gramatyka, pisanie oraz praktyczne słownictwo.", 3, "image", "/img/subjects/jezyk-angielski.png"),
            new SubjectSeed("Chemia", "🧪", "Chemia ogólna, organiczna, obliczenia i doświadczenia.", "Chemia szkolna i maturalna: obliczenia, reakcje, chemia organiczna oraz porządkowanie trudnych tematów.", 4),
            new SubjectSeed("Biologia", "🌿", "Genetyka, anatomia, ekologia i przygotowanie do matury.", "Biologia dla szkoły średniej: genetyka, anatomia, fizjologia, ekologia i praca z arkuszami maturalnymi.", 5),
            new SubjectSeed("Język Niemiecki", "DE", "Podstawy, gramatyka, wymowa i komunikacja.", "Niemiecki od podstaw do poziomu średniozaawansowanego: gramatyka, słownictwo, wymowa i dialogi.", 6, "image", "/img/subjects/jezyk-niemiecki.png"),
            new SubjectSeed("Język Polski", "PL", "Lektury, rozprawki, gramatyka i egzaminy.", "Język polski bez chaosu: lektury, interpretacja tekstów, rozprawka, argumentacja i przygotowanie do egzaminów.", 7, "image", "/img/subjects/jezyk-polski.png"),
            new SubjectSeed("Geografia", "🌍", "Mapy, klimat, gospodarka i zadania maturalne.", "Geografia szkolna i maturalna: mapy, klimat, ludność, gospodarka świata oraz analiza danych i wykresów.", 8)
        };

        foreach (var seed in subjectSeeds)
        {
            var subject = await db.Subjects.SingleOrDefaultAsync(s => s.Name == seed.Name);
            if (subject is null)
            {
                db.Subjects.Add(new Subject
                {
                    Name = seed.Name,
                    IconCss = seed.Symbol,
                    SymbolType = seed.SymbolType,
                    SymbolImagePath = seed.SymbolImagePath,
                    Description = seed.ShortDescription,
                    LongDescription = seed.LongDescription,
                    DisplayOrder = seed.DisplayOrder,
                    IsHidden = false
                });
            }
            else
            {
                subject.IconCss = seed.Symbol;
                if (!string.IsNullOrWhiteSpace(seed.SymbolImagePath))
                {
                    subject.SymbolType = seed.SymbolType;
                    subject.SymbolImagePath = seed.SymbolImagePath;
                }
                else if (string.IsNullOrWhiteSpace(subject.SymbolType))
                {
                    subject.SymbolType = seed.SymbolType;
                }
                subject.DisplayOrder = subject.DisplayOrder <= 0 || subject.DisplayOrder == 99 ? seed.DisplayOrder : subject.DisplayOrder;
                subject.Description = string.IsNullOrWhiteSpace(subject.Description) ? seed.ShortDescription : subject.Description;
                subject.LongDescription = string.IsNullOrWhiteSpace(subject.LongDescription) || subject.LongDescription == subject.Description ? seed.LongDescription : subject.LongDescription;
            }
        }

        await db.SaveChangesAsync();

        var tutorSeeds = new[]
        {
            new TutorSeed("Anna Kowalska", "/img/tutors/anna.svg", "Pomaga w matematyce od podstaw po maturę rozszerzoną.", "Prowadzi matematykę dla szkoły podstawowej i średniej, od zaległości po maturę rozszerzoną. Tłumaczy spokojnie, dużo pracuje na przykładach i pokazuje schematy rozwiązywania zadań. Po zajęciach podpowiada, jak planować powtórki i unikać typowych błędów.", "anna.kowalska@tutors.local", 95m, 1, new[] { "Matematyka" }),
            new TutorSeed("Michał Nowak", "/img/tutors/michal.svg", "Łączy matematykę z fizyką i praktycznymi przykładami.", "Uczy fizyki i matematyki na poziomie szkoły średniej. Lubi eksperymenty, proste analogie i zadania pokazujące, po co naprawdę są wzory.", "michal.nowak@tutors.local", 90m, 2, new[] { "Matematyka", "Fizyka" }),
            new TutorSeed("Ewa Zielińska", "/img/tutors/ewa.svg", "Przygotowuje do sprawdzianów i matury z biologii oraz chemii.", "Specjalizuje się w biologii i chemii dla liceum. Pomaga porządkować materiał, robić czytelne notatki i ćwiczyć zadania maturalne bez bezmyślnego zapamiętywania. Lubi łączyć teorię z przykładami z życia, doświadczeniami i prostymi mapami pojęć oraz quizami.", "ewa.zielinska@tutors.local", 85m, 3, new[] { "Chemia", "Biologia" }),
            new TutorSeed("Thomas Becker", "/img/tutors/thomas.svg", "Prowadzi konwersacje z angielskiego i niemieckiego.", "Lektor języków obcych. Stawia na rozmowę, poprawną wymowę i praktyczne zwroty, które przydają się w szkole i poza nią.", "thomas.becker@tutors.local", 100m, 4, new[] { "Język Angielski", "Język Niemiecki" }),
            new TutorSeed("Katarzyna Wiśniewska", "/img/tutors/katarzyna.svg", "Uczy języka polskiego i angielskiego przez teksty i rozmowę.", "Pracuje z uczniami szkoły podstawowej i średniej. Pomaga pisać rozprawki, analizować lektury oraz swobodniej mówić po angielsku. Na zajęciach łączy teksty kultury, ćwiczenia językowe i rozmowę, dzięki czemu nauka jest uporządkowana, praktyczna i mniej stresująca.", "katarzyna.wisniewska@tutors.local", 88m, 5, new[] { "Język Polski", "Język Angielski" }),
            new TutorSeed("Piotr Wójcik", "/img/tutors/piotr.svg", "Łączy geografię z matematyką i analizą danych.", "Tłumaczy geografię oraz matematykę użytkowo i jasno: mapy, wykresy, skale, procenty i zadania wymagające logicznego myślenia. Pokazuje, jak czytać dane, wyciągać wnioski i nie gubić się w obliczeniach. Interesuje się podróżami, mapami i statystyką sportową.", "piotr.wojcik@tutors.local", 82m, 6, new[] { "Matematyka", "Geografia" }),
            new TutorSeed("Marta Kamińska", "/img/tutors/marta.svg", "Pomaga z chemią i biologią metodą małych kroków.", "Prowadzi zajęcia z chemii i biologii dla szkoły średniej. Dba o schematy, fiszki i jasne powiązanie teorii z zadaniami.", "marta.kaminska@tutors.local", 86m, 7, new[] { "Chemia", "Biologia" }),
            new TutorSeed("Tomasz Lewandowski", "/img/tutors/tomasz.svg", "Specjalizuje się w fizyce szkolnej i maturalnej.", "Uczy fizyki przez rozumienie zjawisk, rysunki i analizę danych z zadań. Pomaga przygotować się do sprawdzianów i matury.", "tomasz.lewandowski@tutors.local", 92m, 8, new[] { "Fizyka" }),
            new TutorSeed("Agnieszka Dąbrowska", "/img/tutors/agnieszka.svg", "Prowadzi niemiecki od podstaw do poziomu B2.", "Pomaga przełamać barierę mówienia po niemiecku. Ćwiczy odmianę, szyk zdania, słownictwo szkolne i krótkie wypowiedzi.", "agnieszka.dabrowska@tutors.local", 84m, 9, new[] { "Język Niemiecki" }),
            new TutorSeed("Paweł Zieliński", "/img/tutors/pawel.svg", "Uczy geografii przez mapy, przykłady i aktualne dane.", "Prowadzi geografię dla szkoły podstawowej i średniej. Lubi pracę z mapą, wykresami oraz przykładami z życia codziennego.", "pawel.zielinski@tutors.local", 80m, 10, new[] { "Geografia" }),
            new TutorSeed("Monika Szymańska", "/img/tutors/monika.svg", "Pomaga w języku polskim, lekturach i pisaniu.", "Uczy języka polskiego z naciskiem na czytanie ze zrozumieniem, interpretację lektur, rozprawki i poprawność językową. Pomaga układać argumenty, pisać bardziej precyzyjnie i oswoić stres przed egzaminem. Po godzinach czyta reportaże i literaturę współczesną.", "monika.szymanska@tutors.local", 83m, 11, new[] { "Język Polski" })
        };

        var subjectsByName = await db.Subjects.ToDictionaryAsync(s => s.Name);

        foreach (var seed in tutorSeeds)
        {
            var tutor = await db.Tutors
                .Include(t => t.TutorSubjects)
                .SingleOrDefaultAsync(t => t.FullName == seed.FullName);

            if (tutor is null)
            {
                tutor = new Tutor
                {
                    FullName = seed.FullName,
                    PhotoUrl = seed.PhotoUrl,
                    Bio = seed.ShortBio,
                    LongBio = seed.LongBio,
                    Email = seed.Email,
                    HourlyRate = seed.HourlyRate,
                    YearsExperience = 5 + (seed.DisplayOrder % 7),
                    DisplayOrder = seed.DisplayOrder,
                    IsActive = true,
                    IsHidden = false
                };
                db.Tutors.Add(tutor);
                await db.SaveChangesAsync();
            }
            else
            {
                tutor.PhotoUrl = string.IsNullOrWhiteSpace(tutor.PhotoUrl) ? seed.PhotoUrl : tutor.PhotoUrl;
                tutor.Bio = string.IsNullOrWhiteSpace(tutor.Bio) ? seed.ShortBio : tutor.Bio;
                tutor.LongBio = string.IsNullOrWhiteSpace(tutor.LongBio) || tutor.LongBio == tutor.Bio ? seed.LongBio : tutor.LongBio;
                tutor.Email = string.IsNullOrWhiteSpace(tutor.Email) ? seed.Email : tutor.Email;
                tutor.HourlyRate = tutor.HourlyRate <= 0 ? seed.HourlyRate : tutor.HourlyRate;
                tutor.DisplayOrder = tutor.DisplayOrder <= 0 || tutor.DisplayOrder == 99 ? seed.DisplayOrder : tutor.DisplayOrder;
            }

            foreach (var subjectName in seed.SubjectNames)
            {
                if (!subjectsByName.TryGetValue(subjectName, out var subject))
                {
                    continue;
                }

                if (!tutor.TutorSubjects.Any(ts => ts.SubjectId == subject.Id))
                {
                    tutor.TutorSubjects.Add(new TutorSubject
                    {
                        TutorId = tutor.Id,
                        SubjectId = subject.Id,
                        LevelName = DefaultLevelName(subjectName)
                    });
                }
            }
        }

        await db.SaveChangesAsync();
        await NormalizeDisplayOrdersAsync(db);
    }

    private static async Task EnsureServiceSeedAsync(ApplicationDbContext db)
    {
        var tutors = await db.Tutors
            .Include(t => t.TutorSubjects).ThenInclude(ts => ts.Subject)
            .ToListAsync();

        foreach (var tutor in tutors)
        {
            foreach (var tutorSubject in tutor.TutorSubjects)
            {
                var serviceExists = await db.Services.AnyAsync(s => s.TutorId == tutor.Id && s.SubjectId == tutorSubject.SubjectId);
                if (serviceExists)
                {
                    continue;
                }

                db.Services.Add(new Service
                {
                    Name = $"{tutorSubject.Subject.Name} z {tutor.FullName}",
                    Description = $"Indywidualne korepetycje online. {tutorSubject.Subject.Description} Poziom: {tutorSubject.LevelName}.",
                    Price = tutor.HourlyRate,
                    DurationMinutes = 60,
                    TutorId = tutor.Id,
                    SubjectId = tutorSubject.SubjectId,
                    IsActive = !tutor.IsHidden && tutor.IsActive && !tutorSubject.Subject.IsHidden,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task EnsureAvailabilitySeedAsync(ApplicationDbContext db)
    {
        var tutors = await db.Tutors
            .Include(t => t.Services).ThenInclude(s => s.Subject)
            .Where(t => t.Services.Any())
            .OrderBy(t => t.DisplayOrder)
            .ThenBy(t => t.FullName)
            .ToListAsync();

        var currentWeekStart = StartOfWeek(DateTime.Today);
        var weekOffsets = Enumerable.Range(-1, 6).ToArray();

        foreach (var tutor in tutors)
        {
            var services = tutor.Services
                .Where(s => s.IsActive && !s.Subject.IsHidden && tutor.IsActive && !tutor.IsHidden)
                .OrderBy(s => s.Subject.Name)
                .ToList();

            if (!services.Any())
            {
                continue;
            }

            var pattern = GetTutorSchedulePattern(tutor.DisplayOrder);
            var serviceIndex = 0;

            foreach (var weekOffset in weekOffsets)
            {
                var weekStart = currentWeekStart.AddDays(weekOffset * 7);

                foreach (var dayOffset in pattern.DayOffsets)
                {
                    var date = weekStart.AddDays(dayOffset);

                    foreach (var hour in pattern.Hours)
                    {
                        var service = services[serviceIndex % services.Count];
                        serviceIndex++;

                        var start = date.AddHours(hour);
                        var end = start.AddMinutes(service.DurationMinutes);

                        var overlaps = await db.TutorAvailabilities.AnyAsync(a =>
                            a.TutorId == tutor.Id &&
                            a.StartAt < end &&
                            start < a.EndAt);

                        if (overlaps)
                        {
                            continue;
                        }

                        db.TutorAvailabilities.Add(new TutorAvailability
                        {
                            TutorId = tutor.Id,
                            ServiceId = service.Id,
                            StartAt = start,
                            EndAt = end,
                            IsActive = true,
                            IsBooked = false
                        });
                    }
                }
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task EnsureReservationSeedAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        var user = await userManager.FindByEmailAsync("user@tutors.local");
        if (user is null)
        {
            return;
        }

        var start = new DateTime(2026, 6, 7);
        var end = new DateTime(2026, 6, 17);

        var candidates = await db.TutorAvailabilities
            .Include(a => a.Service)
            .Where(a => a.StartAt >= start && a.StartAt < end && a.IsActive && !a.IsBooked)
            .OrderBy(a => a.StartAt)
            .ToListAsync();

        var selected = candidates
            .Where((_, index) => index % 2 == 0)
            .Take(Math.Max(1, candidates.Count / 2))
            .ToList();

        var notes = new[]
        {
            "Chciałbym powtórzyć najważniejsze typy zadań i omówić błędy z ostatniego sprawdzianu.",
            "Proszę o przećwiczenie zadań egzaminacyjnych oraz krótkie podsumowanie teorii.",
            "Zależy mi na spokojnym wytłumaczeniu podstaw i kilku zadaniach do samodzielnego rozwiązania.",
            "Chciałbym omówić materiał z ostatnich lekcji oraz przygotować plan powtórek na kolejny tydzień."
        };

        var noteIndex = 0;
        foreach (var slot in selected)
        {
            var exists = await db.Reservations.AnyAsync(r => r.AvailabilityId == slot.Id);
            if (exists)
            {
                continue;
            }

            slot.IsBooked = true;
            db.Reservations.Add(new Reservation
            {
                UserId = user.Id,
                ServiceId = slot.ServiceId,
                AvailabilityId = slot.Id,
                Status = ReservationStatus.Approved,
                Notes = noteIndex < notes.Length ? notes[noteIndex++] : null,
                CreatedAt = DateTime.UtcNow.AddDays(-2),
                UpdatedAt = DateTime.UtcNow.AddDays(-1)
            });
        }

        await db.SaveChangesAsync();
    }

    private static TutorSchedulePattern GetTutorSchedulePattern(int displayOrder)
    {
        return (displayOrder % 6) switch
        {
            0 => new TutorSchedulePattern(new[] { 0, 2 }, new[] { 16, 18 }),
            1 => new TutorSchedulePattern(new[] { 1, 3 }, new[] { 17 }),
            2 => new TutorSchedulePattern(new[] { 0, 4 }, new[] { 16, 19 }),
            3 => new TutorSchedulePattern(new[] { 2 }, new[] { 17, 19 }),
            4 => new TutorSchedulePattern(new[] { 1, 4 }, new[] { 16 }),
            _ => new TutorSchedulePattern(new[] { 0, 2, 3 }, new[] { 18 })
        };
    }

    private static string DefaultLevelName(string subjectName)
    {
        return subjectName switch
        {
            "Język Angielski" => "A2–C1",
            "Język Niemiecki" => "A1–B2",
            "Język Polski" => "szkoła podstawowa / średnia",
            "Geografia" => "szkoła podstawowa / matura",
            "Matematyka" => "egzamin ósmoklasisty / matura",
            "Fizyka" => "szkoła średnia / matura",
            "Chemia" => "szkoła średnia / matura",
            "Biologia" => "szkoła średnia / matura",
            _ => "szkoła podstawowa i średnia"
        };
    }

    private static async Task NormalizeDisplayOrdersAsync(ApplicationDbContext db)
    {
        var subjects = await db.Subjects.OrderBy(s => s.DisplayOrder).ThenBy(s => s.Name).ToListAsync();
        for (var i = 0; i < subjects.Count; i++)
        {
            subjects[i].DisplayOrder = i + 1;
        }

        var tutors = await db.Tutors.OrderBy(t => t.DisplayOrder).ThenBy(t => t.FullName).ToListAsync();
        for (var i = 0; i < tutors.Count; i++)
        {
            tutors[i].DisplayOrder = i + 1;
        }

        await db.SaveChangesAsync();
    }

    private static async Task EnsureCompatibilityColumnsAsync(ApplicationDbContext db)
    {
        await db.Database.OpenConnectionAsync();

        try
        {
            await EnsureColumnAsync(db, "Subjects", "DisplayOrder", "int NOT NULL DEFAULT 0");
            await EnsureColumnAsync(db, "Subjects", "IsHidden", "tinyint(1) NOT NULL DEFAULT 0");
            await EnsureColumnAsync(db, "Subjects", "LongDescription", "varchar(1200) NOT NULL DEFAULT ''");
            await EnsureColumnAsync(db, "Subjects", "SymbolType", "varchar(20) NOT NULL DEFAULT 'emoji'");
            await EnsureColumnAsync(db, "Subjects", "SymbolImagePath", "varchar(500) NULL");
            await EnsureColumnAsync(db, "Tutors", "DisplayOrder", "int NOT NULL DEFAULT 0");
            await EnsureColumnAsync(db, "Tutors", "IsHidden", "tinyint(1) NOT NULL DEFAULT 0");
            await EnsureColumnAsync(db, "Tutors", "LongBio", "varchar(1400) NOT NULL DEFAULT ''");

            await db.Database.ExecuteSqlRawAsync("UPDATE Subjects SET LongDescription = Description WHERE LongDescription = '';");
            await db.Database.ExecuteSqlRawAsync("UPDATE Tutors SET LongBio = Bio WHERE LongBio = '';");
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private static async Task EnsureColumnAsync(ApplicationDbContext db, string tableName, string columnName, string columnDefinition)
    {
        if (!await TableExistsAsync(db, tableName) || await ColumnExistsAsync(db, tableName, columnName))
        {
            return;
        }

        await db.Database.ExecuteSqlRawAsync($"ALTER TABLE `{tableName}` ADD COLUMN `{columnName}` {columnDefinition};");
    }

    private static async Task<bool> TableExistsAsync(ApplicationDbContext db, string tableName)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM information_schema.TABLES
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @tableName;
        """;
        AddParameter(command, "@tableName", tableName);

        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result) > 0;
    }

    private static async Task<bool> ColumnExistsAsync(ApplicationDbContext db, string tableName, string columnName)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @tableName
              AND COLUMN_NAME = @columnName;
        """;
        AddParameter(command, "@tableName", tableName);
        AddParameter(command, "@columnName", columnName);

        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result) > 0;
    }

    private static void AddParameter(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Nie można utworzyć użytkownika seed: {email}. {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }
    }

    private static DateTime StartOfWeek(DateTime date)
    {
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return date.Date.AddDays(-diff);
    }

    private sealed record SubjectSeed(string Name, string Symbol, string ShortDescription, string LongDescription, int DisplayOrder, string SymbolType = "emoji", string? SymbolImagePath = null);
    private sealed record TutorSeed(string FullName, string PhotoUrl, string ShortBio, string LongBio, string Email, decimal HourlyRate, int DisplayOrder, string[] SubjectNames);
    private sealed record TutorSchedulePattern(int[] DayOffsets, int[] Hours);
}
