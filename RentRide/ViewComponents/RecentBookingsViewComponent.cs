using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using RentRide.Models;

namespace RentRide.ViewComponents;

public class RecentBookingsViewComponent : ViewComponent
{
    private readonly IBookingRepository _bookingRepository;

    public RecentBookingsViewComponent(IBookingRepository bookingRepository)
    {
        _bookingRepository = bookingRepository;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = ViewContext.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Content(string.Empty);
        }

        var bookings = await _bookingRepository.GetForUserAsync(userId);
        return View(bookings.Take(5).ToList());
    }
}
