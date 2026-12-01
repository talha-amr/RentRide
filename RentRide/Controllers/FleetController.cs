using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using RentRide.Models;
using RentRide.Models.Repositories;

namespace RentRide.Controllers;

[Authorize(Roles = "Admin,Member")]
public class FleetController : Controller
{
    private readonly ICarRepository _carRepository;
    private readonly IMemoryCache _memoryCache;

    public FleetController(ICarRepository carRepository, IMemoryCache memoryCache)
    {
        _carRepository = carRepository;
        _memoryCache = memoryCache;
    }

    [HttpGet]
    public async Task<IActionResult> AvailableCars()
    {
        var cars = await _memoryCache.GetOrCreateAsync(FleetCacheKeys.AvailableCars, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1);
            return await _carRepository.GetAvailableAsync();
        });

        return PartialView("_AvailableCars", cars ?? new List<Car>());
    }
}
