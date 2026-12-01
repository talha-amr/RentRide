using RentRide.Models.Repositories;

namespace RentRide.Models;

public interface IBookingRepository : IRepository<Booking>
{
    Task<IReadOnlyList<Booking>> GetForUserAsync(string userId);

    Task<IReadOnlyList<Booking>> GetAllWithDetailsAsync();

    Task<bool> TryAddAsync(Booking booking);

    Task<bool> TryApproveAsync(Booking booking);

    Task<bool> HasBookingsForCarAsync(int carId);
}
