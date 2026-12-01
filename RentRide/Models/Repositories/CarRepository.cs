using Microsoft.EntityFrameworkCore;
using RentRide.Data;
using RentRide.Models;

namespace RentRide.Models.Repositories;

public class CarRepository : Repository<Car>, ICarRepository
{
    public CarRepository(RentRideContext context) : base(context)
    {
    }

    public override Task<List<Car>> GetAllAsync()
    {
        return Context.Cars
            .AsNoTracking()
            .OrderBy(car => car.Make)
            .ThenBy(car => car.Model)
            .ToListAsync();
    }

    public Task<List<Car>> GetAvailableAsync()
    {
        return Context.Cars
            .AsNoTracking()
            .Where(car => car.IsAvailable)
            .OrderBy(car => car.Make)
            .ThenBy(car => car.Model)
            .ToListAsync();
    }
}
