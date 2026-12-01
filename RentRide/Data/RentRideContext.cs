using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RentRide.Models;

public class RentRideContext(DbContextOptions<RentRideContext> options) : IdentityDbContext<RentRide.Data.ApplicationUser>(options)
{
    public DbSet<Car> Cars => Set<Car>();

    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Booking>()
            .Property(booking => booking.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Entity<Booking>()
            .HasIndex(booking => new { booking.CarId, booking.StartDate });

        builder.Entity<Booking>()
            .HasOne(booking => booking.Car)
            .WithMany()
            .HasForeignKey(booking => booking.CarId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Booking>()
            .HasOne(booking => booking.User)
            .WithMany()
            .HasForeignKey(booking => booking.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
