using AirlineReservation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AirlineReservation.Infrastructure.Configurations;

public class ContactMessageConfiguration : IEntityTypeConfiguration<ContactMessage>
{
    public void Configure(EntityTypeBuilder<ContactMessage> builder)
    {
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Name)
            .IsRequired()
            .HasMaxLength(ContactMessage.NameMaxLength);

        builder.Property(m => m.Email)
            .IsRequired()
            .HasMaxLength(ContactMessage.EmailMaxLength);

        builder.Property(m => m.Subject)
            .IsRequired()
            .HasMaxLength(ContactMessage.SubjectMaxLength);

        builder.Property(m => m.Message)
            .IsRequired()
            .HasMaxLength(ContactMessage.MessageMaxLength);

        builder.Property(m => m.IsRead)
            .IsRequired()
            .HasDefaultValue(false);

        // Admin inbox: "unread" filter + newest first.
        builder.HasIndex(m => new { m.IsRead, m.CreatedAt });
        builder.HasIndex(m => m.CreatedAt);
    }
}
