using RentRide.Models.Repositories;

namespace RentRide.Models;

public interface ICarRepository : IRepository<Car>
{
    Task<List<Car>> GetAvailableAsync();
}
