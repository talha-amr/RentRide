using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using RentRide.Hubs;
using RentRide.Models;
using RentRide.Models.ViewModels;

namespace RentRide.Controllers;

[Authorize]
public class BookingsController : Controller
{
    private const string BookingDraftSessionKey = "RentRide:BookingDraft";
    private readonly IBookingRepository _bookingRepository;
    private readonly ICarRepository _carRepository;
    private readonly IHubContext<NotificationsHub> _hubContext;

    public BookingsController(
        IBookingRepository bookingRepository,
        ICarRepository carRepository,
        IHubContext<NotificationsHub> hubContext)
    {
        _bookingRepository = bookingRepository;
        _carRepository = carRepository;
        _hubContext = hubContext;
    }

    [Authorize(Roles = "Member")]
    [HttpGet]
    public async Task<IActionResult> Create(int carId)
    {
        var car = await _carRepository.GetByIdAsync(carId);
        if (car is null || !car.IsAvailable)
        {
            return NotFound();
        }

        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        HttpContext.Session.SetString(BookingDraftSessionKey, JsonSerializer.Serialize(new BookingDraft(carId, userId)));
        var startDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        return View(new BookingCreateViewModel
        {
            CarId = car.Id,
            CarName = $"{car.Make} {car.Model}",
            Year = car.Year,
            DailyRate = car.DailyRate,
            StartDate = startDate,
            EndDate = startDate.AddDays(1)
        });
    }

    [Authorize(Roles = "Member")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookingCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new { message = "Choose a valid car and rental dates." });
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (model.StartDate < today || model.EndDate <= model.StartDate)
        {
            return BadRequest(new { message = "Pickup must be today or later, and return must be after pickup." });
        }

        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var draftJson = HttpContext.Session.GetString(BookingDraftSessionKey);
        var draft = draftJson is null ? null : JsonSerializer.Deserialize<BookingDraft>(draftJson);
        if (string.IsNullOrEmpty(userId) || draft is null || draft.UserId != userId || draft.CarId != model.CarId)
        {
            return Conflict(new { message = "Your booking session expired. Open the car booking page again." });
        }

        var car = await _carRepository.GetByIdAsync(model.CarId);
        if (car is null || !car.IsAvailable)
        {
            return NotFound(new { message = "This car is no longer available." });
        }

        var booking = new Booking
        {
            UserId = userId,
            CarId = car.Id,
            StartDate = model.StartDate,
            EndDate = model.EndDate,
            TotalPrice = car.DailyRate * (model.EndDate.DayNumber - model.StartDate.DayNumber),
            Status = BookingStatus.Pending
        };

        if (!await _bookingRepository.TryAddAsync(booking))
        {
            return Conflict(new { message = "This car is already requested for some or all of those dates. Choose different dates." });
        }

        HttpContext.Session.Remove(BookingDraftSessionKey);
        await _hubContext.Clients.Group(NotificationsHub.AdminsGroup).SendAsync(
            "ReceiveNotification",
            new
            {
                title = "New booking request",
                message = $"A new booking request was submitted for {car.Make} {car.Model}.",
                url = Url.Action(nameof(Manage), "Bookings")
            },
            HttpContext.RequestAborted);

        return Ok(new
        {
            bookingId = booking.Id,
            message = "Your booking request was sent to the RentRide team.",
            redirectUrl = Url.Action(nameof(MyBookings), "Bookings")
        });
    }

    [Authorize(Roles = "Member")]
    [HttpGet]
    public async Task<IActionResult> MyBookings()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        return View(await _bookingRepository.GetForUserAsync(userId));
    }

    [Authorize(Roles = "Member")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var booking = await _bookingRepository.GetByIdAsync(id);
        if (booking is null || booking.UserId != userId)
        {
            return NotFound();
        }

        if ((booking.Status != BookingStatus.Pending && booking.Status != BookingStatus.Approved)
            || booking.StartDate <= DateOnly.FromDateTime(DateTime.Today))
        {
            return Conflict(new { message = "This booking can no longer be cancelled online." });
        }

        booking.Status = BookingStatus.Cancelled;
        await _bookingRepository.UpdateAsync(booking);
        await _hubContext.Clients.Group(NotificationsHub.AdminsGroup).SendAsync(
            "ReceiveNotification",
            new
            {
                title = "Booking cancelled",
                message = "A member cancelled a booking.",
                url = Url.Action(nameof(Manage), "Bookings")
            },
            HttpContext.RequestAborted);

        return Ok(new { message = "Booking cancelled." });
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Manage()
    {
        return View(await _bookingRepository.GetAllWithDetailsAsync());
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, BookingStatus status)
    {
        if (status != BookingStatus.Approved && status != BookingStatus.Declined)
        {
            return BadRequest(new { message = "Choose an allowed booking decision." });
        }

        var booking = await _bookingRepository.GetByIdAsync(id);
        if (booking is null)
        {
            return NotFound(new { message = "Booking not found." });
        }

        if (booking.Status != BookingStatus.Pending)
        {
            return Conflict(new { message = "This booking has already been processed." });
        }

        if (status == BookingStatus.Approved)
        {
            if (!await _bookingRepository.TryApproveAsync(booking))
            {
                return Conflict(new { message = "This car already has an approved booking during some or all of those dates." });
            }
        }
        else
        {
            booking.Status = BookingStatus.Declined;
            await _bookingRepository.UpdateAsync(booking);
        }

        var message = status == BookingStatus.Approved
            ? "Your RentRide booking request was approved."
            : "Your RentRide booking request was declined.";
        await _hubContext.Clients.User(booking.UserId).SendAsync(
            "ReceiveNotification",
            new
            {
                title = "Booking update",
                message,
                bookingId = booking.Id,
                status = booking.Status.ToString(),
                url = Url.Action(nameof(MyBookings), "Bookings")
            },
            HttpContext.RequestAborted);

        return Ok(new { status = status.ToString(), message = "Booking " + status.ToString().ToLowerInvariant() + "." });
    }

    private sealed record BookingDraft(int CarId, string UserId);
}
