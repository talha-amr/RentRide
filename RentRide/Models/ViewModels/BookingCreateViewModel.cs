using System.ComponentModel.DataAnnotations;

namespace RentRide.Models.ViewModels;

public class BookingCreateViewModel
{
    [Range(1, int.MaxValue)]
    public int CarId { get; set; }

    public string CarName { get; set; } = string.Empty;

    public int Year { get; set; }

    public decimal DailyRate { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Pickup date")]
    public DateOnly StartDate { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Return date")]
    public DateOnly EndDate { get; set; }
}
