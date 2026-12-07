using FoodAid.Models;

namespace FoodAid.Services;

public interface IDonationService
{
    event Action? OnChange;

    CommunityMetrics Metrics { get; }
    string? LastSupabaseError { get; }

    Task<List<FoodDonation>> GetDonationsAsync(
        FoodCategory category = FoodCategory.All,
        string searchQuery = "",
        string sortBy = "newest",
        string? accessToken = null);

    Task<List<FoodDonation>> GetMyDonationsAsync(string userId, string? accessToken = null);
    Task<FoodDonation?> GetDonationByIdAsync(string id, string? accessToken = null);
    Task<FoodDonation> CreateDonationAsync(FoodDonation donation, UserProfile? actingUser = null);
    Task CancelDonationAsync(string donationId, string? accessToken = null);
    Task<Reservation> CreateReservationAsync(string donationId, int portions, string notes, UserProfile? actingUser = null);
    Task<List<Reservation>> GetReservationsAsync(string? userId = null, string? accessToken = null);
    Task<List<Reservation>> GetReservationsForDonationAsync(string donationId, string? accessToken = null);
    Task<List<Reservation>> GetDonorReservationsAsync(string donorUserId, string? accessToken = null);
    Task<List<Reservation>> GetScheduleReservationsAsync(string userId, string? accessToken = null);
    Task<Reservation?> GetNextUpcomingPickupAsync(string? userId = null, string? accessToken = null);
    Task<List<ActivityItem>> GetRecentActivitiesAsync(string? userId = null, string? accessToken = null);
    Task UpdateReservationStatusAsync(string reservationId, DonationStatus newStatus, string? accessToken = null);
}
