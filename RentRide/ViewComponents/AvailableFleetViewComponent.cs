using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using RentRide.Models;

namespace RentRide.ViewComponents;

public class AvailableFleetViewComponent : ViewComponent
{
    private readonly ICarRepository _carRepository;
    private readonly IMemoryCache _memoryCache;

    public AvailableFleetViewComponent(ICarRepository carRepository, IMemoryCache memoryCache)
    {
        _carRepository = carRepository;
        _memoryCache = memoryCache;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var cars = await _memoryCache.GetOrCreateAsync(FleetCacheKeys.AvailableCars, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1);
            return await _carRepository.GetAvailableAsync();
        });

        return View(cars ?? new List<Car>());
    }
}
