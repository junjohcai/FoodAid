# foodaid — Food Donation Matching Platform

A web-based platform that connects restaurants, bakeries, grocery stores, and individuals with charities and people in need of food. Built with **Blazor Interactive Server (.NET 10)**, **Tailwind CSS**, and **Supabase** (PostgreSQL + Auth REST APIs).

---

## 🚀 Quick Start

To run the application locally from this repository folder:

```powershell
dotnet run
```

Or from the parent directory:

```powershell
dotnet run --project FoodAid
```

Once started, open your browser and navigate to:
👉 **`http://localhost:5108`** (or `https://localhost:7273`)

---

## 🌟 Key Features Implemented

### 1. Unified Account Authentication (`/login`)
- Sign In and Create Account flows backed by **Supabase Auth REST API** (`/auth/v1/token`, `/auth/v1/signup`, `/auth/v1/logout`).
- Every account can both **post donations** and **reserve food** (no separate donor/recipient roles needed).
- Includes an automatic local demo mode (`community@foodaid.org` / `demo1234`) when Supabase keys are not configured.

### 2. Browse Available Donations (`/`)
- **Hero & Impact Banner**: Community counters for meals shared this week and local donors.
- **Category Filter Pills**: Filter instantly by `All food`, `Bakery`, `Produce`, `Prepared meals`, and `Groceries`.
- **Search & Sort**: Search by food title, donor name, or pickup address, and sort by newest, most portions, or expiring soonest.
- **Interactive Food Cards**: Displays category badge, portions available, donor type, pickup window, and `View →` (or `Manage →` for your own listings).
- **Your Next Pickup Widget**: Highlights your next confirmed pickup with scheduled time, location, and details modal.
- **Recent Activity Table**: Tracks your own recent reservations and donations.

### 3. Food Reservation System (`/reservations` & Modal)
- Click **`View →`** on any card to open the food details modal.
- Includes portion selector, allergen notifications, dietary badges, safe storage notes, and pickup address.
- Real-time reservation creation updates available portions across the app and Supabase.

### 4. Food Donation Posting (`/donations` & Modal)
- Click **`+ Post a donation`** anywhere in the app to open the donation posting modal.
- Supports preset food photos (`Bakery`, `Produce`, `Warm Meals`, `Groceries`) or **uploading your own image** (`wwwroot/uploads/`) or pasting a custom URL.
- **My Donations** (`/donations`) tracks all donations posted by your account.

### 5. Pickup Scheduling & Tracking (`/schedule` & Modal)
- View pickups for your reservations and posted donations.
- **Handoff Verification Code**: Unique tokens (e.g., `FA-4821`) for pickup verification.
- **Status Workflow**: Interactive status progression:
  `Confirmed` ➔ `Ready for Pickup` ➔ `Collected` ➔ `Completed`

### 6. Donation History & Reports (`/history`)
- Impact summary metrics (total meals rescued, kg of organic waste diverted, kg CO₂ prevented, estimated food value).
- Filterable activity table (`All Records`, `Reservations`, `Donations`) and `Export Report (CSV)` action.

---

## 🗄️ Supabase Backend Integration

The app connects to Supabase via `IHttpClientFactory` REST calls in [AuthService.cs](Services/AuthService.cs) and [AppStateService.cs](Services/AppStateService.cs).

### 1. Run the Database Schema in Supabase
Open [Services/Supabase/supabase_schema.sql](Services/Supabase/supabase_schema.sql), paste its contents into the [Supabase Dashboard](https://app.supabase.com) ➔ **SQL Editor**, and click **Run**. This creates:
- `profiles` table (with an `auth.users` signup trigger)
- `donations` table (food listings with categories, portions, and location)
- `reservations` table (reserved meals, verification codes, and pickup schedules)
- `activities` table (activity audit log)
- `GRANT` privileges, Row Level Security (RLS) policies, and sample community donations.

### 2. Configure Your Supabase Keys
Update [appsettings.json](appsettings.json) with your Supabase project URL and publishable/anon key:

```json
{
  "Supabase": {
    "Url": "https://your-project.supabase.co",
    "AnonKey": "your-anon-or-publishable-key"
  }
}
```
