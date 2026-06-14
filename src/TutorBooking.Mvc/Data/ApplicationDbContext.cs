using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Mvc.Models;

namespace TutorBooking.Mvc.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Tutor> Tutors => Set<Tutor>();
    public DbSet<TutorSubject> TutorSubjects => Set<TutorSubject>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<TutorAvailability> TutorAvailabilities => Set<TutorAvailability>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Subject>(entity =>
        {
            entity.ToTable("Subjects");
            entity.Property(x => x.Name).HasMaxLength(80).IsRequired();
            entity.Property(x => x.LongDescription).HasMaxLength(1200).HasDefaultValue("");
            entity.HasIndex(x => x.Name).IsUnique();
            entity.Property(x => x.DisplayOrder).HasDefaultValue(0);
            entity.Property(x => x.IsHidden).HasDefaultValue(false);
        });

        builder.Entity<Tutor>(entity =>
        {
            entity.ToTable("Tutors");
            entity.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.LongBio).HasMaxLength(1400).HasDefaultValue("");
            entity.Property(x => x.HourlyRate).HasPrecision(10, 2);
            entity.Property(x => x.DisplayOrder).HasDefaultValue(0);
            entity.Property(x => x.IsHidden).HasDefaultValue(false);
        });

        builder.Entity<TutorSubject>(entity =>
        {
            entity.ToTable("TutorSubjects");
            entity.HasKey(x => new { x.TutorId, x.SubjectId });
            entity.HasOne(x => x.Tutor)
                .WithMany(x => x.TutorSubjects)
                .HasForeignKey(x => x.TutorId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Subject)
                .WithMany(x => x.TutorSubjects)
                .HasForeignKey(x => x.SubjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Service>(entity =>
        {
            entity.ToTable("Services");
            entity.Property(x => x.Price).HasPrecision(10, 2);
            entity.HasOne(x => x.Tutor)
                .WithMany(x => x.Services)
                .HasForeignKey(x => x.TutorId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Subject)
                .WithMany(x => x.Services)
                .HasForeignKey(x => x.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TutorAvailability>(entity =>
        {
            entity.ToTable("TutorAvailabilities");
            entity.HasIndex(x => new { x.ServiceId, x.StartAt });
            entity.HasOne(x => x.Tutor)
                .WithMany(x => x.Availabilities)
                .HasForeignKey(x => x.TutorId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Service)
                .WithMany(x => x.Availabilities)
                .HasForeignKey(x => x.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Reservation>(entity =>
        {
            entity.ToTable("Reservations");
            entity.Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(20);
            entity.HasIndex(x => new { x.UserId, x.CreatedAt });
            entity.HasOne(x => x.User)
                .WithMany(x => x.Reservations)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Service)
                .WithMany(x => x.Reservations)
                .HasForeignKey(x => x.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Availability)
                .WithMany(x => x.Reservations)
                .HasForeignKey(x => x.AvailabilityId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
