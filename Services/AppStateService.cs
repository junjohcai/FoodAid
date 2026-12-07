using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FoodAid.Models;
using FoodAid.Services.Supabase;
using Microsoft.Extensions.Options;

namespace FoodAid.Services;

public class AppStateService : IDonationService
{
    private readonly SupabaseSettings _settings;
    private readonly IHttpClientFactory _httpClientFactory;

    public event Action? OnChange;

    public CommunityMetrics Metrics { get; private set; } = new CommunityMetrics();
    public string? LastSupabaseError { get; private set; }

    private readonly List<FoodDonation> _donations = new();
    private readonly List<Reservation> _reservations = new();
    private readonly List<ActivityItem> _activities = new();

    private bool IsSupabaseConfigured =>
        !string.IsNullOrWhiteSpace(_settings.Url) &&
        !_settings.Url.Contains("your-project.supabase.co", StringComparison.OrdinalIgnoreCase) &&
        !string.IsNullOrWhiteSpace(_settings.AnonKey) &&
        !_settings.AnonKey.Contains("your-anon-key", StringComparison.OrdinalIgnoreCase);

    public AppStateService(IOptions<SupabaseSettings> settings, IHttpClientFactory httpClientFactory)
    {
        _settings = settings.Value;
        _httpClientFactory = httpClientFactory;
        SeedData();
    }

    private void NotifyStateChanged() => OnChange?.Invoke();

    private void SeedData()
    {
        _donations.Add(new FoodDonation
        {
            Id = "item-1",
            Title = "Artisan bread & pastries",
            DonorName = "The Mill Bakery",
            DonorType = "Bakery",
            Category = FoodCategory.Bakery,
            PortionsTotal = 8,
            PortionsAvailable = 8,
            DistanceMiles = 0.8,
            PickupWindow = "Pickup Today, 4–6 PM",
            PickupAddress = "128 Gen. Maxilom Ave, Cebu City, Cebu",
            ImageUrl = "https://images.unsplash.com/photo-1509440159596-0249088772ff?auto=format&fit=crop&w=800&q=80",
            Description = "Freshly baked organic sourdough loaves, rustic baguettes, and assorted croissants from today's batch. Suitable for community dinner or food pantry distribution.",
            DietaryTags = new() { "Vegetarian", "Dairy-Free Loaves", "Freshly Baked" },
            AllergenInfo = "Contains wheat/gluten. May contain traces of sesame.",
            StorageNotes = "Keep at ambient room temperature in paper bag.",
            CreatedAt = DateTime.UtcNow.AddHours(-2)
        });

        _donations.Add(new FoodDonation
        {
            Id = "item-2",
            Title = "Seasonal vegetable box",
            DonorName = "Green Basket Market",
            DonorType = "Grocery Store",
            Category = FoodCategory.Produce,
            PortionsTotal = 12,
            PortionsAvailable = 12,
            DistanceMiles = 1.2,
            PickupWindow = "Pickup Today, 3–5 PM",
            PickupAddress = "45 Gorordo Ave, Lahug, Cebu City, Cebu",
            ImageUrl = "https://images.unsplash.com/photo-1610348725531-843dff563e2c?auto=format&fit=crop&w=800&q=80",
            Description = "Crisp organic carrots, heirloom bell peppers, leafy kale, cherry tomatoes, and sweet potatoes. Harvested locally and surplus from today's market stand.",
            DietaryTags = new() { "100% Vegan", "Organic", "Gluten-Free" },
            AllergenInfo = "No known allergens.",
            StorageNotes = "Keep refrigerated upon receipt.",
            CreatedAt = DateTime.UtcNow.AddHours(-3)
        });

        _donations.Add(new FoodDonation
        {
            Id = "item-3",
            Title = "Wholesome lunch bowls",
            DonorName = "Harvest Kitchen",
            DonorType = "Restaurant",
            Category = FoodCategory.PreparedMeals,
            PortionsTotal = 6,
            PortionsAvailable = 6,
            DistanceMiles = 0.5,
            PickupWindow = "Pickup Today, 2–4 PM",
            PickupAddress = "IT Park, Apas, Cebu City, Cebu",
            ImageUrl = "https://images.unsplash.com/photo-1546069901-ba9599a7e63c?auto=format&fit=crop&w=800&q=80",
            Description = "Nutrient-packed warm quinoa bowls topped with roasted butternut squash, spiced chickpeas, baby spinach, and tahini dressing. Packed in compostable containers.",
            DietaryTags = new() { "Vegetarian", "Nut-Free", "Halal-friendly" },
            AllergenInfo = "Contains sesame (tahini).",
            StorageNotes = "Keep chilled under 4°C or reheat above 75°C before serving.",
            CreatedAt = DateTime.UtcNow.AddHours(-4)
        });

        _donations.Add(new FoodDonation
        {
            Id = "item-4",
            Title = "Pantry staples & canned goods",
            DonorName = "Sunrise Grocery",
            DonorType = "Supermarket",
            Category = FoodCategory.Groceries,
            PortionsTotal = 15,
            PortionsAvailable = 15,
            DistanceMiles = 1.8,
            PickupWindow = "Pickup Today, 5–7 PM",
            PickupAddress = "88 Osmeña Blvd, Cebu City, Cebu",
            ImageUrl = "https://images.unsplash.com/photo-1588964895597-cfccd6e2dbf9?auto=format&fit=crop&w=800&q=80",
            Description = "Assorted non-perishable pantry items including brown rice, canned legumes, pasta, crushed tomatoes, and olive oil. Sealed packaging with long shelf life.",
            DietaryTags = new() { "Vegetarian", "Shelf-Stable", "Pantry Essentials" },
            AllergenInfo = "See individual packaging.",
            StorageNotes = "Store in dry pantry.",
            CreatedAt = DateTime.UtcNow.AddHours(-5)
        });

        _donations.Add(new FoodDonation
        {
            Id = "item-5",
            Title = "Morning bagels & spreads",
            DonorName = "Daily Bagel Co.",
            DonorType = "Bakery",
            Category = FoodCategory.Bakery,
            PortionsTotal = 10,
            PortionsAvailable = 10,
            DistanceMiles = 2.1,
            PickupWindow = "Pickup Today, 4–5:30 PM",
            PickupAddress = "214 Escario St, Capitol Site, Cebu City, Cebu",
            ImageUrl = "https://images.unsplash.com/photo-1555507036-ab1f4038808a?auto=format&fit=crop&w=800&q=80",
            Description = "Assorted bagels (sesame, plain, whole wheat, everything) baked this morning plus sealed cream cheese tubs.",
            DietaryTags = new() { "Vegetarian", "Freshly Baked" },
            AllergenInfo = "Contains wheat, dairy, sesame.",
            StorageNotes = "Room temperature for bagels; refrigerate spreads.",
            CreatedAt = DateTime.UtcNow.AddHours(-6)
        });

        _donations.Add(new FoodDonation
        {
            Id = "item-6",
            Title = "Fresh fruit boxes & citrus",
            DonorName = "Busay Highland Orchards",
            DonorType = "Urban Farm",
            Category = FoodCategory.Produce,
            PortionsTotal = 14,
            PortionsAvailable = 14,
            DistanceMiles = 3.0,
            PickupWindow = "Pickup Tomorrow, 9–11 AM",
            PickupAddress = "Transcentral Hwy, Busay, Cebu City, Cebu",
            ImageUrl = "https://images.unsplash.com/photo-1619566636858-adf3ef46400b?auto=format&fit=crop&w=800&q=80",
            Description = "Fresh Cebu mangoes, sweet pineapples, and bananas ripe and ready for snacking or community kitchens.",
            DietaryTags = new() { "100% Vegan", "Raw", "Vitamin C" },
            AllergenInfo = "None",
            StorageNotes = "Cool place.",
            CreatedAt = DateTime.UtcNow.AddHours(-7)
        });

        _reservations.Add(new Reservation
        {
            Id = "res-1",
            DonationId = "item-4",
            RecipientUserId = "demo-user-ch",
            DonationTitle = "Fresh fruit & pantry essentials",
            DonorName = "Sunrise Grocery",
            RecipientName = "Community Hub",
            RecipientRole = "Verified organization",
            PortionsReserved = 10,
            PickupSchedule = "TODAY, JUN 18 • 4:00 – 5:00 PM",
            PickupAddress = "88 Osmeña Blvd, Cebu City, Cebu",
            Status = DonationStatus.Confirmed,
            ReservationDate = new DateTime(2025, 6, 18, 14, 0, 0),
            VerificationCode = "FA-4821",
            ContactPhone = "+63 32 254 0142",
            Notes = "Please bring two carts or heavy tote bags. Ring side bell at delivery bay."
        });

        _reservations.Add(new Reservation
        {
            Id = "res-2",
            DonationId = "item-1",
            RecipientUserId = "demo-user-ch",
            DonationTitle = "Surplus sandwich selection",
            DonorName = "Artisan Cafe",
            RecipientName = "Community Hub",
            RecipientRole = "Verified organization",
            PortionsReserved = 15,
            PickupSchedule = "JUN 16, 2025 • 3:00 – 4:00 PM",
            PickupAddress = "Colon St, Downtown Cebu City, Cebu",
            Status = DonationStatus.Collected,
            ReservationDate = new DateTime(2025, 6, 16, 11, 0, 0),
            VerificationCode = "FA-2910",
            ContactPhone = "+63 32 254 0188"
        });

        _activities.Add(new ActivityItem
        {
            Id = "act-1",
            DonationTitle = "Fresh fruit & pantry essentials",
            Type = ActivityType.Reservation,
            Date = new DateTime(2025, 6, 18),
            DateFormatted = "Jun 18, 2025",
            QuantityFormatted = "10 portions",
            Status = "Confirmed"
        });

        _activities.Add(new ActivityItem
        {
            Id = "act-2",
            DonationTitle = "Surplus sandwich selection",
            Type = ActivityType.Reservation,
            Date = new DateTime(2025, 6, 16),
            DateFormatted = "Jun 16, 2025",
            QuantityFormatted = "15 portions",
            Status = "Collected"
        });

        _activities.Add(new ActivityItem
        {
            Id = "act-3",
            DonationTitle = "Garden vegetables",
            Type = ActivityType.Donation,
            Date = new DateTime(2025, 6, 14),
            DateFormatted = "Jun 14, 2025",
            QuantityFormatted = "8 portions",
            Status = "Completed"
        });
    }

    public async Task<List<FoodDonation>> GetDonationsAsync(
        FoodCategory category = FoodCategory.All,
        string searchQuery = "",
        string sortBy = "newest",
        string? accessToken = null)
    {
        IEnumerable<FoodDonation> source;

        if (IsSupabaseConfigured)
        {
            var remote = await FetchSupabaseDonationsAsync(accessToken);
            source = remote ?? Enumerable.Empty<FoodDonation>();
        }
        else
        {
            source = _donations;
        }

        var query = source.Where(d => d.Status == DonationStatus.Available && d.PortionsAvailable > 0);

        if (category != FoodCategory.All)
        {
            query = query.Where(d => d.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            var term = searchQuery.Trim().ToLowerInvariant();
            query = query.Where(d =>
                d.Title.ToLowerInvariant().Contains(term) ||
                d.DonorName.ToLowerInvariant().Contains(term) ||
                d.PickupAddress.ToLowerInvariant().Contains(term) ||
                d.CategoryDisplayName.ToLowerInvariant().Contains(term));
        }

        query = sortBy switch
        {
            "portions" => query.OrderByDescending(d => d.PortionsAvailable),
            "expiring" => query.OrderBy(d => d.ExpiresAt),
            _ => query.OrderByDescending(d => d.CreatedAt)
        };

        return query.ToList();
    }

    public async Task<List<FoodDonation>> GetMyDonationsAsync(string userId, string? accessToken = null)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return new List<FoodDonation>();

        if (IsSupabaseConfigured)
        {
            var remote = await FetchSupabaseDonationsAsync(accessToken, userId);
            return remote ?? new List<FoodDonation>();
        }

        return _donations
            .Where(d => string.Equals(d.DonorUserId, userId, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(d => d.CreatedAt)
            .ToList();
    }

    public async Task<FoodDonation?> GetDonationByIdAsync(string id, string? accessToken = null)
    {
        if (IsSupabaseConfigured)
        {
            var list = await FetchSupabaseDonationsAsync(accessToken);
            return list?.FirstOrDefault(d => d.Id == id);
        }
        return _donations.FirstOrDefault(d => d.Id == id);
    }

    public async Task<FoodDonation> CreateDonationAsync(FoodDonation donation, UserProfile? actingUser = null)
    {
        if (IsSupabaseConfigured && (actingUser == null || string.IsNullOrWhiteSpace(actingUser.AccessToken)))
            throw new InvalidOperationException("You must be signed in to post a donation.");

        donation.Id = Guid.NewGuid().ToString();
        donation.CreatedAt = DateTime.UtcNow;
        donation.PortionsAvailable = donation.PortionsTotal;
        donation.Status = DonationStatus.Available;
        donation.DonorUserId = actingUser?.Id;

        if (donation.MaxPortionsPerReservation is <= 0)
            donation.MaxPortionsPerReservation = null;
        else if (donation.MaxPortionsPerReservation > donation.PortionsTotal)
            donation.MaxPortionsPerReservation = donation.PortionsTotal;

        if (string.IsNullOrWhiteSpace(donation.ImageUrl))
        {
            donation.ImageUrl = donation.Category switch
            {
                FoodCategory.Bakery => "https://images.unsplash.com/photo-1509440159596-0249088772ff?auto=format&fit=crop&w=800&q=80",
                FoodCategory.Produce => "https://images.unsplash.com/photo-1610348725531-843dff563e2c?auto=format&fit=crop&w=800&q=80",
                FoodCategory.PreparedMeals => "https://images.unsplash.com/photo-1546069901-ba9599a7e63c?auto=format&fit=crop&w=800&q=80",
                _ => "https://images.unsplash.com/photo-1588964895597-cfccd6e2dbf9?auto=format&fit=crop&w=800&q=80"
            };
        }

        if (IsSupabaseConfigured)
        {
            await PostSupabaseDonationAsync(donation, actingUser?.AccessToken);
            await PostSupabaseActivityAsync(new ActivityItem
            {
                DonationTitle = donation.Title,
                Type = ActivityType.Donation,
                DateFormatted = DateTime.UtcNow.ToString("MMM dd, yyyy"),
                QuantityFormatted = $"{donation.PortionsTotal} portions",
                Status = "Available"
            }, actingUser?.AccessToken);
        }
        else
        {
            _donations.Insert(0, donation);
            _activities.Insert(0, new ActivityItem
            {
                DonationTitle = donation.Title,
                Type = ActivityType.Donation,
                Date = DateTime.UtcNow,
                DateFormatted = DateTime.UtcNow.ToString("MMM dd, yyyy"),
                QuantityFormatted = $"{donation.PortionsTotal} portions",
                Status = "Available"
            });
        }

        Metrics.TotalMealsSaved += donation.PortionsTotal;
        Metrics.MealsSharedThisWeek += donation.PortionsTotal;

        NotifyStateChanged();
        return donation;
    }

    public async Task CancelDonationAsync(string donationId, string? accessToken = null)
    {
        if (string.IsNullOrWhiteSpace(donationId)) return;

        if (IsSupabaseConfigured)
        {
            if (string.IsNullOrWhiteSpace(accessToken))
                throw new InvalidOperationException("You must be signed in to cancel a listing.");

            await PatchSupabaseDonationPortionsAsync(donationId, 0, DonationStatus.Cancelled, accessToken);
            NotifyStateChanged();
            return;
        }

        var donation = _donations.FirstOrDefault(d => d.Id == donationId);
        if (donation != null)
        {
            donation.PortionsAvailable = 0;
            donation.Status = DonationStatus.Cancelled;
            NotifyStateChanged();
        }
    }

    public async Task<Reservation> CreateReservationAsync(string donationId, int portions, string notes, UserProfile? actingUser = null)
    {
        if (IsSupabaseConfigured && (actingUser == null || string.IsNullOrWhiteSpace(actingUser.AccessToken)))
            throw new InvalidOperationException("You must be signed in to reserve a donation.");

        var donation = await GetDonationByIdAsync(donationId, actingUser?.AccessToken)
            ?? throw new InvalidOperationException("Donation not found.");

        if (actingUser != null && !string.IsNullOrWhiteSpace(donation.DonorUserId) &&
            string.Equals(donation.DonorUserId, actingUser.Id, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("You cannot reserve portions from your own donation.");
        }

        if (donation.Status != DonationStatus.Available || donation.PortionsAvailable <= 0)
            throw new InvalidOperationException("Sorry, this donation is no longer available.");

        if (portions <= 0)
            throw new InvalidOperationException("Please select at least 1 portion to reserve.");

        if (portions > donation.PortionsAvailable)
            throw new InvalidOperationException($"Only {donation.PortionsAvailable} portion(s) remain available.");

        if (donation.MaxPortionsPerReservation is > 0 && actingUser != null)
        {
            var existingForDonation = await GetReservationsForDonationAsync(donation.Id, actingUser.AccessToken);
            var alreadyReserved = existingForDonation
                .Where(r => r.Status != DonationStatus.Cancelled &&
                            string.Equals(r.RecipientUserId, actingUser.Id, StringComparison.OrdinalIgnoreCase))
                .Sum(r => r.PortionsReserved);

            var remainingAllowance = donation.MaxPortionsPerReservation.Value - alreadyReserved;
            if (remainingAllowance <= 0)
                throw new InvalidOperationException($"You have already reached the limit of {donation.MaxPortionsPerReservation.Value} portion(s) for this donation.");

            if (portions > remainingAllowance)
                throw new InvalidOperationException($"This donation is limited to {donation.MaxPortionsPerReservation.Value} portion(s) per person (you can reserve up to {remainingAllowance} more).");
        }

        var remaining = Math.Max(0, donation.PortionsAvailable - portions);
        var nextStatus = remaining == 0 ? DonationStatus.Reserved : DonationStatus.Available;

        var res = new Reservation
        {
            Id = Guid.NewGuid().ToString(),
            DonationId = donation.Id,
            RecipientUserId = actingUser?.Id,
            DonationTitle = donation.Title,
            DonorName = donation.DonorName,
            RecipientName = actingUser?.Name ?? "Guest Recipient",
            RecipientRole = actingUser?.Badge ?? "Community Member",
            PortionsReserved = portions,
            PickupSchedule = donation.PickupWindow,
            PickupAddress = donation.PickupAddress,
            Status = DonationStatus.Confirmed,
            ReservationDate = DateTime.UtcNow,
            Notes = notes
        };

        if (IsSupabaseConfigured)
        {
            await PostSupabaseReservationAsync(res, actingUser?.AccessToken);
            await PatchSupabaseDonationPortionsAsync(donation.Id, remaining, nextStatus, actingUser?.AccessToken);
            await PostSupabaseActivityAsync(new ActivityItem
            {
                DonationTitle = donation.Title,
                Type = ActivityType.Reservation,
                DateFormatted = DateTime.UtcNow.ToString("MMM dd, yyyy"),
                QuantityFormatted = $"{portions} portions",
                Status = "Confirmed"
            }, actingUser?.AccessToken);
        }
        else
        {
            donation.PortionsAvailable = remaining;
            donation.Status = nextStatus;
            _reservations.Insert(0, res);
            _activities.Insert(0, new ActivityItem
            {
                DonationTitle = donation.Title,
                Type = ActivityType.Reservation,
                Date = DateTime.UtcNow,
                DateFormatted = DateTime.UtcNow.ToString("MMM dd, yyyy"),
                QuantityFormatted = $"{portions} portions",
                Status = "Confirmed"
            });
        }

        NotifyStateChanged();
        return res;
    }

    public async Task<List<Reservation>> GetReservationsAsync(string? userId = null, string? accessToken = null)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return new List<Reservation>();

        if (IsSupabaseConfigured)
        {
            var remote = await FetchSupabaseReservationsAsync(accessToken, userId);
            return remote ?? new List<Reservation>();
        }

        return _reservations
            .Where(r => string.Equals(r.RecipientUserId, userId, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(r => r.ReservationDate)
            .ToList();
    }

    public async Task<List<Reservation>> GetReservationsForDonationAsync(string donationId, string? accessToken = null)
    {
        if (string.IsNullOrWhiteSpace(donationId))
            return new List<Reservation>();

        if (IsSupabaseConfigured)
        {
            var remote = await FetchSupabaseReservationsByDonationAsync(donationId, accessToken);
            return remote ?? new List<Reservation>();
        }

        return _reservations
            .Where(r => string.Equals(r.DonationId, donationId, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(r => r.ReservationDate)
            .ToList();
    }

    public async Task<List<Reservation>> GetDonorReservationsAsync(string donorUserId, string? accessToken = null)
    {
        if (string.IsNullOrWhiteSpace(donorUserId))
            return new List<Reservation>();

        var myDonationIds = (await GetMyDonationsAsync(donorUserId, accessToken))
            .Select(d => d.Id)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (myDonationIds.Count == 0)
            return new List<Reservation>();

        if (IsSupabaseConfigured)
        {
            var allRemote = await FetchSupabaseReservationsAsync(accessToken) ?? new List<Reservation>();
            return allRemote
                .Where(r => myDonationIds.Contains(r.DonationId))
                .OrderByDescending(r => r.ReservationDate)
                .ToList();
        }

        return _reservations
            .Where(r => myDonationIds.Contains(r.DonationId))
            .OrderByDescending(r => r.ReservationDate)
            .ToList();
    }

    public async Task<List<Reservation>> GetScheduleReservationsAsync(string userId, string? accessToken = null)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return new List<Reservation>();

        var myDonationIds = (await GetMyDonationsAsync(userId, accessToken))
            .Select(d => d.Id)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (IsSupabaseConfigured)
        {
            var allRemote = await FetchSupabaseReservationsAsync(accessToken) ?? new List<Reservation>();
            return allRemote
                .Where(r => string.Equals(r.RecipientUserId, userId, StringComparison.OrdinalIgnoreCase)
                         || myDonationIds.Contains(r.DonationId))
                .OrderByDescending(r => r.ReservationDate)
                .ToList();
        }

        return _reservations
            .Where(r => string.Equals(r.RecipientUserId, userId, StringComparison.OrdinalIgnoreCase)
                     || myDonationIds.Contains(r.DonationId))
            .OrderByDescending(r => r.ReservationDate)
            .ToList();
    }

    public async Task<Reservation?> GetNextUpcomingPickupAsync(string? userId = null, string? accessToken = null)
    {
        var list = await GetReservationsAsync(userId, accessToken);
        return list.FirstOrDefault(r => r.Status == DonationStatus.Confirmed || r.Status == DonationStatus.ReadyForPickup);
    }

    public async Task<List<ActivityItem>> GetRecentActivitiesAsync(string? userId = null, string? accessToken = null)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return new List<ActivityItem>();

        if (!IsSupabaseConfigured && string.Equals(userId, "demo-user-ch", StringComparison.OrdinalIgnoreCase))
            return _activities.Take(15).ToList();

        var myDonations = await GetMyDonationsAsync(userId, accessToken);
        var myReservations = await GetReservationsAsync(userId, accessToken);

        var items = new List<ActivityItem>();

        foreach (var d in myDonations)
        {
            items.Add(new ActivityItem
            {
                Id = $"don-{d.Id}",
                DonationTitle = d.Title,
                Type = ActivityType.Donation,
                Date = d.CreatedAt,
                DateFormatted = d.CreatedAt.ToString("MMM dd, yyyy"),
                QuantityFormatted = $"{d.PortionsTotal} portions",
                Status = d.Status.ToString()
            });
        }

        foreach (var r in myReservations)
        {
            items.Add(new ActivityItem
            {
                Id = $"res-{r.Id}",
                DonationTitle = r.DonationTitle,
                Type = ActivityType.Reservation,
                Date = r.ReservationDate,
                DateFormatted = r.ReservationDate.ToString("MMM dd, yyyy"),
                QuantityFormatted = $"{r.PortionsReserved} portions",
                Status = r.Status.ToString()
            });
        }

        return items.OrderByDescending(a => a.Date).Take(20).ToList();
    }

    public async Task UpdateReservationStatusAsync(string reservationId, DonationStatus newStatus, string? accessToken = null)
    {
        if (IsSupabaseConfigured)
        {
            if (string.IsNullOrWhiteSpace(accessToken))
                throw new InvalidOperationException("You must be signed in to update reservation status.");

            var allRemote = await FetchSupabaseReservationsAsync(accessToken);
            var existing = allRemote?.FirstOrDefault(r => string.Equals(r.Id, reservationId, StringComparison.OrdinalIgnoreCase));

            await PatchSupabaseReservationStatusAsync(reservationId, newStatus, accessToken);

            // Restore portions to the donation if transitioning into Cancelled from an active status
            if (existing != null && existing.Status != DonationStatus.Cancelled && newStatus == DonationStatus.Cancelled)
            {
                var donation = await GetDonationByIdAsync(existing.DonationId, accessToken);
                if (donation != null && donation.Status != DonationStatus.Cancelled)
                {
                    var restored = Math.Min(donation.PortionsTotal, donation.PortionsAvailable + existing.PortionsReserved);
                    await PatchSupabaseDonationPortionsAsync(donation.Id, restored, DonationStatus.Available, accessToken);
                }
            }

            NotifyStateChanged();
            return;
        }

        var res = _reservations.FirstOrDefault(r => r.Id == reservationId);
        if (res != null)
        {
            var prevStatus = res.Status;
            res.Status = newStatus;

            if (prevStatus != DonationStatus.Cancelled && newStatus == DonationStatus.Cancelled)
            {
                var donation = _donations.FirstOrDefault(d => d.Id == res.DonationId);
                if (donation != null && donation.Status != DonationStatus.Cancelled)
                {
                    donation.PortionsAvailable = Math.Min(donation.PortionsTotal, donation.PortionsAvailable + res.PortionsReserved);
                    donation.Status = DonationStatus.Available;
                }
            }

            var act = _activities.FirstOrDefault(a => a.DonationTitle == res.DonationTitle);
            if (act != null)
            {
                act.Status = newStatus.ToString();
            }
            NotifyStateChanged();
        }
    }

    // --- Supabase PostgREST Helpers ---

    private HttpClient CreateSupabaseClient(string? accessToken = null)
    {
        var client = _httpClientFactory.CreateClient("Supabase");
        client.DefaultRequestHeaders.Remove("apikey");
        client.DefaultRequestHeaders.Add("apikey", _settings.AnonKey);
        client.DefaultRequestHeaders.Authorization = null;

        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }
        else if (_settings.AnonKey.StartsWith("eyJ", StringComparison.Ordinal))
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _settings.AnonKey);
        }

        return client;
    }

    private async Task<List<FoodDonation>?> FetchSupabaseDonationsAsync(string? accessToken = null, string? donorUserId = null)
    {
        try
        {
            var client = CreateSupabaseClient(accessToken);
            var filter = string.IsNullOrWhiteSpace(donorUserId) ? "" : $"&donor_id=eq.{Uri.EscapeDataString(donorUserId)}";
            var url = $"{_settings.Url.TrimEnd('/')}/rest/v1/donations?select=*{filter}&order=created_at.desc";
            var resp = await client.GetAsync(url);
            if (!resp.IsSuccessStatusCode)
            {
                var err = await resp.Content.ReadAsStringAsync();
                LastSupabaseError = $"Supabase read donations failed ({(int)resp.StatusCode}): {err}";
                Console.Error.WriteLine($"[Supabase] {LastSupabaseError}");
                return null;
            }

            LastSupabaseError = null;
            var rows = await resp.Content.ReadFromJsonAsync<List<DonationRow>>();
            if (rows == null) return null;

            return rows.Select(r => new FoodDonation
            {
                Id = r.Id,
                DonorUserId = r.DonorId,
                Title = r.Title,
                DonorName = r.DonorName,
                DonorType = r.DonorType ?? "Donor",
                Category = Enum.TryParse<FoodCategory>(r.Category, out var cat) ? cat : FoodCategory.Other,
                PortionsTotal = r.PortionsTotal,
                PortionsAvailable = r.PortionsAvailable,
                MaxPortionsPerReservation = r.MaxPortionsPerUser,
                DistanceMiles = (double)r.DistanceMiles,
                PickupWindow = r.PickupWindow,
                PickupAddress = r.PickupAddress,
                ImageUrl = r.ImageUrl ?? "",
                Description = r.Description ?? "",
                DietaryTags = r.DietaryTags?.ToList() ?? new(),
                AllergenInfo = r.AllergenInfo ?? "",
                StorageNotes = r.StorageNotes ?? "",
                CreatedAt = r.CreatedAt,
                ExpiresAt = r.ExpiresAt,
                Status = Enum.TryParse<DonationStatus>(r.Status, out var st) ? st : DonationStatus.Available
            }).ToList();
        }
        catch (Exception ex)
        {
            LastSupabaseError = $"Supabase connection error: {ex.Message}";
            Console.Error.WriteLine($"[Supabase] Fetch donations failed: {ex.Message}");
            return null;
        }
    }

    private static async Task EnsureSupabaseSuccessAsync(HttpResponseMessage resp, string operation)
    {
        if (!resp.IsSuccessStatusCode)
        {
            var err = await resp.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Supabase {operation} failed ({(int)resp.StatusCode}): {err}");
        }
    }

    private async Task PostSupabaseDonationAsync(FoodDonation d, string? accessToken)
    {
        var client = CreateSupabaseClient(accessToken);
        var url = $"{_settings.Url.TrimEnd('/')}/rest/v1/donations";
        var payload = new
        {
            id = Guid.TryParse(d.Id, out var idGuid) ? idGuid : Guid.NewGuid(),
            donor_id = Guid.TryParse(d.DonorUserId, out var uid) ? uid : (Guid?)null,
            title = d.Title,
            donor_name = d.DonorName,
            donor_type = d.DonorType,
            category = d.Category.ToString(),
            portions_total = d.PortionsTotal,
            portions_available = d.PortionsAvailable,
            max_portions_per_user = d.MaxPortionsPerReservation,
            distance_miles = d.DistanceMiles,
            pickup_window = d.PickupWindow,
            pickup_address = d.PickupAddress,
            image_url = d.ImageUrl,
            description = d.Description,
            dietary_tags = d.DietaryTags.ToArray(),
            allergen_info = d.AllergenInfo,
            storage_notes = d.StorageNotes,
            status = d.Status.ToString(),
            expires_at = d.ExpiresAt
        };
        var resp = await client.PostAsJsonAsync(url, payload);
        await EnsureSupabaseSuccessAsync(resp, "insert donation");
    }

    private async Task PatchSupabaseDonationPortionsAsync(string donationId, int remaining, DonationStatus status, string? accessToken)
    {
        var client = CreateSupabaseClient(accessToken);
        var url = $"{_settings.Url.TrimEnd('/')}/rest/v1/donations?id=eq.{donationId}";
        var req = new HttpRequestMessage(HttpMethod.Patch, url)
        {
            Content = JsonContent.Create(new { portions_available = remaining, status = status.ToString() })
        };
        var resp = await client.SendAsync(req);
        await EnsureSupabaseSuccessAsync(resp, "update donation portions");
    }

    private async Task<List<Reservation>?> FetchSupabaseReservationsAsync(string? accessToken = null, string? recipientUserId = null)
    {
        try
        {
            var client = CreateSupabaseClient(accessToken);
            var filter = string.IsNullOrWhiteSpace(recipientUserId) ? "" : $"&recipient_id=eq.{Uri.EscapeDataString(recipientUserId)}";
            var url = $"{_settings.Url.TrimEnd('/')}/rest/v1/reservations?select=*{filter}&order=created_at.desc";
            var resp = await client.GetAsync(url);
            if (!resp.IsSuccessStatusCode)
            {
                var err = await resp.Content.ReadAsStringAsync();
                LastSupabaseError ??= $"Supabase read reservations failed ({(int)resp.StatusCode}): {err}";
                Console.Error.WriteLine($"[Supabase] {LastSupabaseError}");
                return null;
            }
            var rows = await resp.Content.ReadFromJsonAsync<List<ReservationRow>>();
            if (rows == null) return null;

            return rows.Select(r => new Reservation
            {
                Id = r.Id,
                DonationId = r.DonationId,
                RecipientUserId = r.RecipientId,
                DonationTitle = r.DonationTitle,
                DonorName = r.DonorName,
                RecipientName = r.RecipientName,
                RecipientRole = r.RecipientRole ?? "Member",
                PortionsReserved = r.PortionsReserved,
                PickupSchedule = r.PickupSchedule,
                PickupAddress = r.PickupAddress,
                Status = Enum.TryParse<DonationStatus>(r.Status, out var st) ? st : DonationStatus.Confirmed,
                ReservationDate = r.CreatedAt,
                VerificationCode = r.VerificationCode,
                Notes = r.Notes ?? ""
            }).ToList();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[Supabase] Fetch reservations failed: {ex.Message}");
            return null;
        }
    }

    private async Task<List<Reservation>?> FetchSupabaseReservationsByDonationAsync(string donationId, string? accessToken = null)
    {
        try
        {
            var client = CreateSupabaseClient(accessToken);
            var url = $"{_settings.Url.TrimEnd('/')}/rest/v1/reservations?select=*&donation_id=eq.{Uri.EscapeDataString(donationId)}&order=created_at.desc";
            var resp = await client.GetAsync(url);
            if (!resp.IsSuccessStatusCode)
            {
                var err = await resp.Content.ReadAsStringAsync();
                LastSupabaseError ??= $"Supabase read donation reservations failed ({(int)resp.StatusCode}): {err}";
                Console.Error.WriteLine($"[Supabase] {LastSupabaseError}");
                return null;
            }
            var rows = await resp.Content.ReadFromJsonAsync<List<ReservationRow>>();
            if (rows == null) return null;

            return rows.Select(r => new Reservation
            {
                Id = r.Id,
                DonationId = r.DonationId,
                RecipientUserId = r.RecipientId,
                DonationTitle = r.DonationTitle,
                DonorName = r.DonorName,
                RecipientName = r.RecipientName,
                RecipientRole = r.RecipientRole ?? "Member",
                PortionsReserved = r.PortionsReserved,
                PickupSchedule = r.PickupSchedule,
                PickupAddress = r.PickupAddress,
                Status = Enum.TryParse<DonationStatus>(r.Status, out var st) ? st : DonationStatus.Confirmed,
                ReservationDate = r.CreatedAt,
                VerificationCode = r.VerificationCode,
                Notes = r.Notes ?? ""
            }).ToList();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[Supabase] Fetch donation reservations failed: {ex.Message}");
            return null;
        }
    }

    private async Task PostSupabaseReservationAsync(Reservation r, string? accessToken)
    {
        var client = CreateSupabaseClient(accessToken);
        var url = $"{_settings.Url.TrimEnd('/')}/rest/v1/reservations";
        var payload = new
        {
            id = Guid.TryParse(r.Id, out var idGuid) ? idGuid : Guid.NewGuid(),
            donation_id = Guid.TryParse(r.DonationId, out var did) ? did : Guid.Empty,
            recipient_id = Guid.TryParse(r.RecipientUserId, out var uid) ? uid : (Guid?)null,
            donation_title = r.DonationTitle,
            donor_name = r.DonorName,
            recipient_name = r.RecipientName,
            recipient_role = r.RecipientRole,
            portions_reserved = r.PortionsReserved,
            pickup_schedule = r.PickupSchedule,
            pickup_address = r.PickupAddress,
            status = r.Status.ToString(),
            verification_code = r.VerificationCode,
            notes = r.Notes
        };
        var resp = await client.PostAsJsonAsync(url, payload);
        await EnsureSupabaseSuccessAsync(resp, "insert reservation");
    }

    private async Task PatchSupabaseReservationStatusAsync(string reservationId, DonationStatus status, string? accessToken)
    {
        var client = CreateSupabaseClient(accessToken);
        var url = $"{_settings.Url.TrimEnd('/')}/rest/v1/reservations?id=eq.{reservationId}";
        var req = new HttpRequestMessage(HttpMethod.Patch, url)
        {
            Content = JsonContent.Create(new { status = status.ToString() })
        };
        var resp = await client.SendAsync(req);
        await EnsureSupabaseSuccessAsync(resp, "update reservation status");
    }

    private async Task<List<ActivityItem>?> FetchSupabaseActivitiesAsync()
    {
        try
        {
            var client = CreateSupabaseClient();
            var url = $"{_settings.Url.TrimEnd('/')}/rest/v1/activities?select=*&order=created_at.desc&limit=15";
            var rows = await client.GetFromJsonAsync<List<ActivityRow>>(url);
            if (rows == null) return null;

            return rows.Select(a => new ActivityItem
            {
                Id = a.Id,
                DonationTitle = a.DonationTitle,
                Type = Enum.TryParse<ActivityType>(a.ActivityType, out var t) ? t : ActivityType.Reservation,
                Date = a.CreatedAt,
                DateFormatted = a.DateFormatted,
                QuantityFormatted = a.QuantityFormatted,
                Status = a.Status
            }).ToList();
        }
        catch
        {
            return null;
        }
    }

    private async Task PostSupabaseActivityAsync(ActivityItem act, string? accessToken)
    {
        var client = CreateSupabaseClient(accessToken);
        var url = $"{_settings.Url.TrimEnd('/')}/rest/v1/activities";
        var payload = new
        {
            donation_title = act.DonationTitle,
            activity_type = act.Type.ToString(),
            date_formatted = act.DateFormatted,
            quantity_formatted = act.QuantityFormatted,
            status = act.Status
        };
        var resp = await client.PostAsJsonAsync(url, payload);
        await EnsureSupabaseSuccessAsync(resp, "insert activity");
    }

    private sealed class DonationRow
    {
        [JsonPropertyName("id")] public string Id { get; set; } = "";
        [JsonPropertyName("donor_id")] public string? DonorId { get; set; }
        [JsonPropertyName("title")] public string Title { get; set; } = "";
        [JsonPropertyName("donor_name")] public string DonorName { get; set; } = "";
        [JsonPropertyName("donor_type")] public string? DonorType { get; set; }
        [JsonPropertyName("category")] public string Category { get; set; } = "Other";
        [JsonPropertyName("portions_total")] public int PortionsTotal { get; set; }
        [JsonPropertyName("portions_available")] public int PortionsAvailable { get; set; }
        [JsonPropertyName("max_portions_per_user")] public int? MaxPortionsPerUser { get; set; }
        [JsonPropertyName("distance_miles")] public decimal DistanceMiles { get; set; }
        [JsonPropertyName("pickup_window")] public string PickupWindow { get; set; } = "";
        [JsonPropertyName("pickup_address")] public string PickupAddress { get; set; } = "";
        [JsonPropertyName("image_url")] public string? ImageUrl { get; set; }
        [JsonPropertyName("description")] public string? Description { get; set; }
        [JsonPropertyName("dietary_tags")] public string[]? DietaryTags { get; set; }
        [JsonPropertyName("allergen_info")] public string? AllergenInfo { get; set; }
        [JsonPropertyName("storage_notes")] public string? StorageNotes { get; set; }
        [JsonPropertyName("status")] public string Status { get; set; } = "Available";
        [JsonPropertyName("created_at")] public DateTime CreatedAt { get; set; }
        [JsonPropertyName("expires_at")] public DateTime ExpiresAt { get; set; }
    }

    private sealed class ReservationRow
    {
        [JsonPropertyName("id")] public string Id { get; set; } = "";
        [JsonPropertyName("donation_id")] public string DonationId { get; set; } = "";
        [JsonPropertyName("recipient_id")] public string? RecipientId { get; set; }
        [JsonPropertyName("donation_title")] public string DonationTitle { get; set; } = "";
        [JsonPropertyName("donor_name")] public string DonorName { get; set; } = "";
        [JsonPropertyName("recipient_name")] public string RecipientName { get; set; } = "";
        [JsonPropertyName("recipient_role")] public string? RecipientRole { get; set; }
        [JsonPropertyName("portions_reserved")] public int PortionsReserved { get; set; }
        [JsonPropertyName("pickup_schedule")] public string PickupSchedule { get; set; } = "";
        [JsonPropertyName("pickup_address")] public string PickupAddress { get; set; } = "";
        [JsonPropertyName("status")] public string Status { get; set; } = "Confirmed";
        [JsonPropertyName("verification_code")] public string VerificationCode { get; set; } = "";
        [JsonPropertyName("notes")] public string? Notes { get; set; }
        [JsonPropertyName("created_at")] public DateTime CreatedAt { get; set; }
    }

    private sealed class ActivityRow
    {
        [JsonPropertyName("id")] public string Id { get; set; } = "";
        [JsonPropertyName("donation_title")] public string DonationTitle { get; set; } = "";
        [JsonPropertyName("activity_type")] public string ActivityType { get; set; } = "Reservation";
        [JsonPropertyName("date_formatted")] public string DateFormatted { get; set; } = "";
        [JsonPropertyName("quantity_formatted")] public string QuantityFormatted { get; set; } = "";
        [JsonPropertyName("status")] public string Status { get; set; } = "";
        [JsonPropertyName("created_at")] public DateTime CreatedAt { get; set; }
    }
}
