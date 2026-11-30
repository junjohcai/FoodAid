using FoodAid.Models;

namespace FoodAid.Services;

public interface IDonationService
{
    event Action? OnChange;

    CommunityMetrics Metrics { get; }
    string SelectedLocation { get; set; }

    Task<List<FoodDonation>> GetDonationsAsync(
        FoodCategory category = FoodCategory.All,
        string searchQuery = "",
        double maxDistanceMiles = 5.0,
        string sortBy = "newest");

    Task<FoodDonation?> GetDonationByIdAsync(string id);
    Task<FoodDonation> CreateDonationAsync(FoodDonation donation, UserProfile? actingUser = null);
    Task<Reservation> CreateReservationAsync(string donationId, int portions, string notes, UserProfile? actingUser = null);
    Task<List<Reservation>> GetReservationsAsync(string? userId = null);
    Task<Reservation?> GetNextUpcomingPickupAsync(string? userId = null);
    Task<List<ActivityItem>> GetRecentActivitiesAsync();
    Task UpdateReservationStatusAsync(string reservationId, DonationStatus newStatus, string? accessToken = null);
}
