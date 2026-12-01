using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using RentRide.Models;
using RentRide.Models.ViewModels;

namespace RentRide.ViewComponents;

public class BookingSummaryViewComponent : ViewComponent
{
    private readonly IBookingRepository _bookingRepository;

    public BookingSummaryViewComponent(IBookingRepository bookingRepository)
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
        var today = DateOnly.FromDateTime(DateTime.Today);
        var model = new BookingSummaryViewModel
        {
            TotalRequests = bookings.Count,
            UpcomingApproved = bookings.Count(booking =>
                booking.Status == BookingStatus.Approved && booking.StartDate >= today)
        };

        return View(model);
    }
}
