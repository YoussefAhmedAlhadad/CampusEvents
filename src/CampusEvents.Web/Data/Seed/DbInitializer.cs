using CampusEvents.Web.Helpers;
using CampusEvents.Web.Models.Constants;
using CampusEvents.Web.Models.Entities;
using CampusEvents.Web.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Web.Data.Seed;

/// <summary>
/// Seeds realistic, non-personal sample data for development and MVP demonstration.
/// </summary>
public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext context, IPasswordHasher<User> passwordHasher)
    {
        if (!await context.Roles.AnyAsync())
        {
            var roles = new List<Role>
            {
                new() { Name = RoleNames.Admin },
                new() { Name = RoleNames.Organizer },
                new() { Name = RoleNames.Student }
            };

            await context.Roles.AddRangeAsync(roles);
            await context.SaveChangesAsync();
        }

        if (!await context.Categories.AnyAsync())
        {
            var categories = new List<Category>
            {
                new() { Name = "Workshop", Description = "Hands-on technical and skill-building sessions." },
                new() { Name = "Competition", Description = "Hackathons, coding contests, and student challenges." },
                new() { Name = "Meetup", Description = "Community networking and peer knowledge sharing." },
                new() { Name = "Seminar", Description = "Talks, panels, and academic or industry guest lectures." }
            };

            await context.Categories.AddRangeAsync(categories);
            await context.SaveChangesAsync();
        }

        if (!await context.Users.AnyAsync())
        {
            var adminRole = await context.Roles.SingleAsync(r => r.Name == RoleNames.Admin);
            var organizerRole = await context.Roles.SingleAsync(r => r.Name == RoleNames.Organizer);
            var studentRole = await context.Roles.SingleAsync(r => r.Name == RoleNames.Student);

            var users = new List<User>
            {
                CreateUser("Platform Administrator", "admin@campus.edu", adminRole.Id, "Demo@1234", passwordHasher),
                CreateUser("Tech Club Organizer", "organizer@campus.edu", organizerRole.Id, "Demo@1234", passwordHasher),
                CreateUser("Robotics Society Organizer", "robotics@campus.edu", organizerRole.Id, "Demo@1234", passwordHasher),
                CreateUser("Amina Hassan", "amina.student@campus.edu", studentRole.Id, "Demo@1234", passwordHasher),
                CreateUser("Omar Khaled", "omar.student@campus.edu", studentRole.Id, "Demo@1234", passwordHasher)
            };

            await context.Users.AddRangeAsync(users);
            await context.SaveChangesAsync();
        }

        if (!await context.Events.AnyAsync())
        {
            var techOrganizer = await context.Users.SingleAsync(u => u.Email == "organizer@campus.edu");
            var roboticsOrganizer = await context.Users.SingleAsync(u => u.Email == "robotics@campus.edu");

            var workshopCat = await context.Categories.SingleAsync(c => c.Name == "Workshop");
            var competitionCat = await context.Categories.SingleAsync(c => c.Name == "Competition");
            var meetupCat = await context.Categories.SingleAsync(c => c.Name == "Meetup");
            var seminarCat = await context.Categories.SingleAsync(c => c.Name == "Seminar");

            var now = AppClock.Now;
            var utcNow = DateTime.UtcNow;

            var events = new List<Event>
            {
                new()
                {
                    Title = "ASP.NET Core MVC Fundamentals Workshop",
                    Description = "A practical workshop covering MVC architecture, Entity Framework Core, and clean separation of concerns.",
                    EventDate = now.AddDays(10),
                    RegistrationDeadline = now.AddDays(8),
                    Venue = "Engineering Building - Lab 204",
                    TotalCapacity = 40,
                    RemainingSeats = 38,
                    Status = EventStatus.Published,
                    CategoryId = workshopCat.Id,
                    OrganizerId = techOrganizer.Id,
                    CreatedAt = utcNow
                },
                new()
                {
                    Title = "Campus Coding Sprint",
                    Description = "Team-based problem-solving competition focused on algorithms and data structures.",
                    EventDate = now.AddDays(14),
                    RegistrationDeadline = now.AddDays(12),
                    Venue = "Innovation Hall A",
                    TotalCapacity = 2,
                    RemainingSeats = 0,
                    Status = EventStatus.Published,
                    CategoryId = competitionCat.Id,
                    OrganizerId = techOrganizer.Id,
                    CreatedAt = utcNow
                },
                new()
                {
                    Title = "Web Design & Accessibility Meetup",
                    Description = "Open student meetup discussing modern CSS Grid, Flexbox layouts, and accessible web interfaces.",
                    EventDate = now.AddDays(21),
                    Venue = "Student Center - Room 102",
                    TotalCapacity = 50,
                    RemainingSeats = 50,
                    Status = EventStatus.Published,
                    CategoryId = meetupCat.Id,
                    OrganizerId = roboticsOrganizer.Id,
                    CreatedAt = utcNow
                },
                new()
                {
                    Title = "AI & Cloud Architecture Talk",
                    Description = "Technical seminar on scalable cloud architectures. Early registration window has closed.",
                    EventDate = now.AddDays(16),
                    RegistrationDeadline = now.AddDays(-1),
                    Venue = "Main Auditorium",
                    TotalCapacity = 35,
                    RemainingSeats = 22,
                    Status = EventStatus.Published,
                    CategoryId = seminarCat.Id,
                    OrganizerId = techOrganizer.Id,
                    CreatedAt = utcNow.AddDays(-10)
                },
                new()
                {
                    Title = "Embedded Systems Showcase (Draft)",
                    Description = "Upcoming hardware and robotics project showcase currently being finalized.",
                    EventDate = now.AddDays(30),
                    Venue = "Main Auditorium",
                    TotalCapacity = 80,
                    RemainingSeats = 80,
                    Status = EventStatus.Draft,
                    CategoryId = seminarCat.Id,
                    OrganizerId = roboticsOrganizer.Id,
                    CreatedAt = utcNow
                },
                new()
                {
                    Title = "Outdoor Tech Fair",
                    Description = "Outdoor student clubs exhibition (cancelled due to venue maintenance).",
                    EventDate = now.AddDays(18),
                    Venue = "Central Campus Courtyard",
                    TotalCapacity = 100,
                    RemainingSeats = 100,
                    Status = EventStatus.Cancelled,
                    CategoryId = meetupCat.Id,
                    OrganizerId = techOrganizer.Id,
                    CreatedAt = utcNow
                },
                new()
                {
                    Title = "Freshmen Orientation Tech Seminar",
                    Description = "Introductory seminar held earlier in the semester for new computer science students.",
                    EventDate = now.AddDays(-7),
                    Venue = "Seminar Room B",
                    TotalCapacity = 60,
                    RemainingSeats = 15,
                    Status = EventStatus.Published,
                    CategoryId = seminarCat.Id,
                    OrganizerId = techOrganizer.Id,
                    CreatedAt = utcNow.AddDays(-20)
                }
            };

            await context.Events.AddRangeAsync(events);
            await context.SaveChangesAsync();
        }
        else
        {
            // Idempotently backfill sample RegistrationDeadline data for existing databases.
            var now = AppClock.Now;
            var utcNow = DateTime.UtcNow;
            var workshop = await context.Events
                .FirstOrDefaultAsync(e => e.Title == "ASP.NET Core MVC Fundamentals Workshop");
            if (workshop is not null && !workshop.RegistrationDeadline.HasValue && workshop.EventDate > now)
            {
                workshop.RegistrationDeadline = workshop.EventDate.AddDays(-2);
                await context.SaveChangesAsync();
            }

            if (!await context.Events.AnyAsync(e => e.Title == "AI & Cloud Architecture Talk"))
            {
                var techOrganizer = await context.Users.FirstOrDefaultAsync(u => u.Email == "organizer@campus.edu");
                var seminarCat = await context.Categories.FirstOrDefaultAsync(c => c.Name == "Seminar");

                if (techOrganizer is not null && seminarCat is not null)
                {
                    await context.Events.AddAsync(new Event
                    {
                        Title = "AI & Cloud Architecture Talk",
                        Description = "Technical seminar on scalable cloud architectures. Early registration window has closed.",
                        EventDate = now.AddDays(16),
                        RegistrationDeadline = now.AddDays(-1),
                        Venue = "Main Auditorium",
                        TotalCapacity = 35,
                        RemainingSeats = 22,
                        Status = EventStatus.Published,
                        CategoryId = seminarCat.Id,
                        OrganizerId = techOrganizer.Id,
                        CreatedAt = utcNow.AddDays(-10)
                    });
                    await context.SaveChangesAsync();
                }
            }
        }

        if (!await context.EventRegistrations.AnyAsync())
        {
            var amina = await context.Users.SingleAsync(u => u.Email == "amina.student@campus.edu");
            var omar = await context.Users.SingleAsync(u => u.Email == "omar.student@campus.edu");

            var mvcWorkshop = await context.Events.SingleAsync(e => e.Title == "ASP.NET Core MVC Fundamentals Workshop");
            var codingSprint = await context.Events.SingleAsync(e => e.Title == "Campus Coding Sprint");

            var now = DateTime.UtcNow;

            var registrations = new List<EventRegistration>
            {
                new()
                {
                    EventId = mvcWorkshop.Id,
                    StudentId = amina.Id,
                    RegisteredAt = now.AddHours(-12),
                    Status = RegistrationStatus.Confirmed
                },
                new()
                {
                    EventId = mvcWorkshop.Id,
                    StudentId = omar.Id,
                    RegisteredAt = now.AddHours(-10),
                    Status = RegistrationStatus.Confirmed
                },
                new()
                {
                    EventId = codingSprint.Id,
                    StudentId = amina.Id,
                    RegisteredAt = now.AddHours(-8),
                    Status = RegistrationStatus.Confirmed
                },
                new()
                {
                    EventId = codingSprint.Id,
                    StudentId = omar.Id,
                    RegisteredAt = now.AddHours(-6),
                    Status = RegistrationStatus.Confirmed
                }
            };

            await context.EventRegistrations.AddRangeAsync(registrations);
            await context.SaveChangesAsync();
        }
    }

    private static User CreateUser(
        string fullName,
        string email,
        int roleId,
        string plainPassword,
        IPasswordHasher<User> passwordHasher)
    {
        var user = new User
        {
            FullName = fullName,
            Email = email,
            RoleId = roleId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = passwordHasher.HashPassword(user, plainPassword);
        return user;
    }
}
