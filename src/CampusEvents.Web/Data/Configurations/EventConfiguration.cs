using CampusEvents.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusEvents.Web.Data.Configurations;

public class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.ToTable("Events", t =>
        {
            t.HasCheckConstraint("CK_Events_TotalCapacity", "[TotalCapacity] > 0");
            t.HasCheckConstraint("CK_Events_RemainingSeats", "[RemainingSeats] >= 0 AND [RemainingSeats] <= [TotalCapacity]");
        });

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Title)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(e => e.Description)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(e => e.Venue)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(e => e.EventDate)
            .IsRequired();

        builder.Property(e => e.RegistrationDeadline)
            .IsRequired(false);

        builder.Property(e => e.TotalCapacity)
            .IsRequired();

        builder.Property(e => e.RemainingSeats)
            .IsRequired();

        builder.Property(e => e.Status)
            .IsRequired();

        builder.Property(e => e.CreatedAt)
            .IsRequired();

        builder.HasIndex(e => e.EventDate);
        builder.HasIndex(e => e.Status);

        builder.HasOne(e => e.Category)
            .WithMany(c => c.Events)
            .HasForeignKey(e => e.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Organizer)
            .WithMany(u => u.OrganizedEvents)
            .HasForeignKey(e => e.OrganizerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
