using System.Reflection.Emit;
using Microsoft.EntityFrameworkCore;
namespace StudySpot.Models;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Space> Spaces => Set<Space>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<LibrarySetting> Settings => Set<LibrarySetting>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AppUser>().HasIndex(u => u.Email).IsUnique();

        b.Entity<LibrarySetting>().HasData(new LibrarySetting
        {
            Id = 1,
            OpenTime = new TimeSpan(8, 0, 0),
            CloseTime = new TimeSpan(20, 0, 0),
            MaxHoursPerBooking = 3,
            MaxActiveBookings = 2,
            NoShowGraceMinutes = 15
        });

        b.Entity<Space>().HasData(
            new Space { Id = 1, Name = "Seat 1F-01", Type = "Seat", Floor = 1, Capacity = 1 },
            new Space { Id = 2, Name = "Seat 1F-02", Type = "Seat", Floor = 1, Capacity = 1 },
            new Space { Id = 3, Name = "Study Pod P1", Type = "StudyPod", Floor = 2, Capacity = 1 },
            new Space { Id = 4, Name = "Study Pod P2", Type = "StudyPod", Floor = 2, Capacity = 1 },
            new Space { Id = 5, Name = "Group Room G1", Type = "GroupRoom", Floor = 2, Capacity = 6 },
            new Space { Id = 6, Name = "Group Room G2", Type = "GroupRoom", Floor = 3, Capacity = 8 });
    }
}