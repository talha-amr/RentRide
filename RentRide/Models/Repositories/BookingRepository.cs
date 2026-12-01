using System.Data;
using Microsoft.EntityFrameworkCore;
using RentRide.Data;
using RentRide.Models;

namespace RentRide.Models.Repositories;

public class BookingRepository : Repository<Booking>, IBookingRepository
{
    public BookingRepository(RentRideContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Booking>> GetForUserAsync(string userId)
    {
        return await Context.Bookings
            .AsNoTracking()
            .Include(booking => booking.Car)
            .Where(booking => booking.UserId == userId)
            .OrderByDescending(booking => booking.CreatedAtUtc)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Booking>> GetAllWithDetailsAsync()
    {
        return await Context.Bookings
            .AsNoTracking()
            .Include(booking => booking.Car)
            .Include(booking => booking.User)
            .OrderByDescending(booking => booking.CreatedAtUtc)
            .ToListAsync();
    }

    public async Task<bool> TryAddAsync(Booking booking)
    {
        if (booking.EndDate <= booking.StartDate)
        {
            return false;
        }

        await using var transaction = await Context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var carIsAvailable = await Context.Cars
            .AnyAsync(car => car.Id == booking.CarId && car.IsAvailable);
        if (!carIsAvailable)
        {
            return false;
        }

        var hasConflict = await Context.Bookings
            .AnyAsync(existing => existing.CarId == booking.CarId
                && (existing.Status == BookingStatus.Pending || existing.Status == BookingStatus.Approved)
                && existing.StartDate < booking.EndDate
                && existing.EndDate > booking.StartDate);
        if (hasConflict)
        {
            return false;
        }

        await Context.Bookings.AddAsync(booking);
        await Context.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    public async Task<bool> TryApproveAsync(Booking booking)
    {
        await using var transaction = await Context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var hasApprovedConflict = await Context.Bookings
            .AnyAsync(existing => existing.Id != booking.Id
                && existing.CarId == booking.CarId
                && existing.Status == BookingStatus.Approved
                && existing.StartDate < booking.EndDate
                && existing.EndDate > booking.StartDate);
        if (hasApprovedConflict)
        {
            return false;
        }

        booking.Status = BookingStatus.Approved;
        await Context.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    public Task<bool> HasBookingsForCarAsync(int carId)
    {
        return Context.Bookings.AnyAsync(booking => booking.CarId == carId);
    }
}
