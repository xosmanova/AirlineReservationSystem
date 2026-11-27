using AirlineReservation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AirlineReservation.Infrastructure.Configurations;

public class FlightSeatBlockConfiguration : IEntityTypeConfiguration<FlightSeatBlock>
{
    public void Configure(EntityTypeBuilder<FlightSeatBlock> builder)
    {
        builder.ToTable("FlightSeatBlocks");

        builder.HasKey(b => b.Id);

        // Filtered unique index: a seat cannot be actively blocked more than once for the same flight
        builder.HasIndex(b => new { b.FlightId, b.SeatId })
            .HasFilter("[IsDeleted] = 0")
            .IsUnique();

        builder.Property(b => b.Reason)
            .HasMaxLength(250);

        builder.Property(b => b.BlockedBy)
            .HasMaxLength(150);

        builder.HasOne(b => b.Flight)
            .WithMany(f => f.SeatBlocks)
            .HasForeignKey(b => b.FlightId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Seat)
            .WithMany(s => s.SeatBlocks)
            .HasForeignKey(b => b.SeatId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
