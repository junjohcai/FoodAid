using System.ComponentModel.DataAnnotations;

namespace FoodAid.Models;

public enum FoodCategory
{
    All,
    Bakery,
    Produce,
    PreparedMeals,
    Groceries,
    Dairy,
    Beverages,
    Other
}

public enum DonationStatus
{
    Available,
    Reserved,
    Confirmed,
    ReadyForPickup,
    Collected,
    Completed,
    Cancelled
}

public enum ActivityType
{
    Reservation,
    Donation
}

public class FoodDonation
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string? DonorUserId { get; set; }

    [Required(ErrorMessage = "Title is required")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Donor name is required")]
    public string DonorName { get; set; } = string.Empty;

    public string DonorType { get; set; } = "Bakery";

    public FoodCategory Category { get; set; } = FoodCategory.Produce;

    [Range(1, 1000, ErrorMessage = "Portions must be at least 1")]
    public int PortionsTotal { get; set; } = 8;

    public int PortionsAvailable { get; set; } = 8;

    public int? MaxPortionsPerReservation { get; set; }

    public double DistanceMiles { get; set; } = 0.8;

    [Required(ErrorMessage = "Pickup window is required")]
    public string PickupWindow { get; set; } = "Pickup Today, 4–6 PM";

    [Required(ErrorMessage = "Pickup address is required")]
    public string PickupAddress { get; set; } = "88 Osmeña Blvd, Cebu City, Cebu";

    public string ImageUrl { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public List<string> DietaryTags { get; set; } = new();

    public string AllergenInfo { get; set; } = string.Empty;

    public string StorageNotes { get; set; } = "Store in a cool dry area. Safe handling guidelines apply.";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddDays(1);

    public DonationStatus Status { get; set; } = DonationStatus.Available;

    public string CategoryDisplayName => Category switch
    {
        FoodCategory.PreparedMeals => "Prepared meals",
        _ => Category.ToString()
    };
}

public class Reservation
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string? RecipientUserId { get; set; }
    public string DonationId { get; set; } = string.Empty;
    public string DonationTitle { get; set; } = string.Empty;
    public string DonorName { get; set; } = string.Empty;
    public string RecipientName { get; set; } = "Community Hub";
    public string RecipientRole { get; set; } = "Verified organization";
    public int PortionsReserved { get; set; } = 1;
    public string PickupSchedule { get; set; } = "TODAY, JUN 18 • 4:00 – 5:00 PM";
    public string PickupAddress { get; set; } = string.Empty;
    public DonationStatus Status { get; set; } = DonationStatus.Confirmed;
    public DateTime ReservationDate { get; set; } = DateTime.UtcNow;
    public string VerificationCode { get; set; } = "FA-" + Random.Shared.Next(1000, 9999);
    public string ContactPhone { get; set; } = "+63 32 254 0198";
    public string Notes { get; set; } = string.Empty;
}

public class ActivityItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string DonationTitle { get; set; } = string.Empty;
    public ActivityType Type { get; set; } = ActivityType.Reservation;
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public string DateFormatted { get; set; } = string.Empty;
    public string QuantityFormatted { get; set; } = string.Empty;
    public string Status { get; set; } = "Confirmed";
}

public class UserProfile
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Name { get; set; } = "Guest";
    public string Initials { get; set; } = "G";
    public string AccountType { get; set; } = "Community Member";
    public string Badge { get; set; } = "Member";
    public string Location { get; set; } = "Cebu City, Cebu";
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
    public DateTime? TokenExpiresAtUtc { get; set; }
    public int MealsSaved { get; set; } = 0;
}

public class LoginRequest
{
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    public string Password { get; set; } = string.Empty;
}

public class RegisterRequest
{
    [Required(ErrorMessage = "Full name or organization name is required")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [MinLength(6, ErrorMessage = "Password must be at least 6 characters")]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string AccountType { get; set; } = "Community Organization";

    public string Location { get; set; } = "Cebu City, Cebu";
}

public class AuthResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string? InfoMessage { get; set; }
    public UserProfile? User { get; set; }
}

public class CommunityMetrics
{
    public int MealsSharedThisWeek { get; set; } = 126;
    public int LocalDonorsCount { get; set; } = 38;
    public int TotalMealsSaved { get; set; } = 12480;
    public double WasteAvoidedKg { get; set; } = 6240;
    public double Co2AvoidedKg { get; set; } = 3120;
}
