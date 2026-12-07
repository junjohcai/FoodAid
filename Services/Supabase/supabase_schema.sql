-- =========================================================================
-- foodaid Supabase Database Schema
-- Run this in the Supabase SQL Editor (https://app.supabase.com)
-- =========================================================================

-- Enable UUID extension
create extension if not exists "uuid-ossp";

-- 1. PROFILES (Unified Accounts: any member can both donate & reserve)
create table if not exists public.profiles (
    id uuid primary key references auth.users(id) on delete cascade,
    email text,
    name text not null,
    account_type text not null default 'Community Organization',
    badge text default 'Verified member',
    location text default 'Cebu City, Cebu',
    phone text,
    avatar_url text,
    created_at timestamp with time zone default timezone('utc'::text, now()) not null
);

-- Automatically create a profile row whenever a user signs up via Supabase Auth
create or replace function public.handle_new_user()
returns trigger
language plpgsql
security definer set search_path = public
as $$
begin
    insert into public.profiles (id, email, name, account_type, badge, location)
    values (
        new.id,
        new.email,
        coalesce(new.raw_user_meta_data->>'name', split_part(new.email, '@', 1)),
        coalesce(new.raw_user_meta_data->>'account_type', 'Community Member'),
        coalesce(new.raw_user_meta_data->>'account_type', 'Community Member'),
        coalesce(new.raw_user_meta_data->>'location', 'Cebu City, Cebu')
    );
    return new;
end;
$$;

drop trigger if exists on_auth_user_created on auth.users;
create trigger on_auth_user_created
    after insert on auth.users
    for each row execute procedure public.handle_new_user();

-- 2. FOOD DONATIONS
create table if not exists public.donations (
    id uuid primary key default uuid_generate_v4(),
    donor_id uuid references auth.users(id) on delete set null,
    title text not null,
    donor_name text not null,
    donor_type text not null default 'Bakery',
    category text not null check (category in ('Bakery', 'Produce', 'PreparedMeals', 'Groceries', 'Dairy', 'Beverages', 'Other')),
    portions_total integer not null check (portions_total > 0),
    portions_available integer not null check (portions_available >= 0),
    max_portions_per_user integer check (max_portions_per_user is null or max_portions_per_user > 0),
    distance_miles numeric(4, 2) default 0.8,
    pickup_window text not null,
    pickup_address text not null,
    image_url text,
    description text,
    dietary_tags text[] default array[]::text[],
    allergen_info text,
    storage_notes text,
    status text not null default 'Available' check (status in ('Available', 'Reserved', 'Completed', 'Cancelled')),
    created_at timestamp with time zone default timezone('utc'::text, now()) not null,
    expires_at timestamp with time zone not null
);

alter table public.donations add column if not exists donor_id uuid references auth.users(id) on delete set null;
alter table public.donations add column if not exists storage_notes text;
alter table public.donations add column if not exists max_portions_per_user integer;

-- 3. FOOD RESERVATIONS
create table if not exists public.reservations (
    id uuid primary key default uuid_generate_v4(),
    donation_id uuid references public.donations(id) on delete cascade not null,
    recipient_id uuid references auth.users(id) on delete set null,
    donation_title text not null,
    donor_name text not null,
    recipient_name text not null,
    recipient_role text default 'Community Member',
    portions_reserved integer not null check (portions_reserved > 0),
    pickup_schedule text not null,
    pickup_address text not null,
    status text not null default 'Confirmed' check (status in ('Pending', 'Confirmed', 'ReadyForPickup', 'Collected', 'Completed', 'Cancelled')),
    verification_code text not null,
    notes text,
    created_at timestamp with time zone default timezone('utc'::text, now()) not null
);

alter table public.reservations add column if not exists recipient_id uuid references auth.users(id) on delete set null;

-- 4. ACTIVITY LOGS / AUDIT
create table if not exists public.activities (
    id uuid primary key default uuid_generate_v4(),
    donation_title text not null,
    activity_type text not null check (activity_type in ('Donation', 'Reservation')),
    date_formatted text not null,
    quantity_formatted text not null,
    status text not null,
    created_at timestamp with time zone default timezone('utc'::text, now()) not null
);

-- Grant API role privileges on schema and tables
grant usage on schema public to anon, authenticated, service_role;
grant select on public.profiles, public.donations, public.reservations, public.activities to anon, authenticated;
grant insert, update, delete on public.profiles, public.donations, public.reservations, public.activities to authenticated;
grant all on public.profiles, public.donations, public.reservations, public.activities to service_role;
grant usage, select on all sequences in schema public to anon, authenticated;

-- Enable Row Level Security (RLS)
alter table public.profiles enable row level security;
alter table public.donations enable row level security;
alter table public.reservations enable row level security;
alter table public.activities enable row level security;

-- Read Policies (drop first so script is safe to re-run)
drop policy if exists "Public read access on profiles" on public.profiles;
create policy "Public read access on profiles"
    on public.profiles for select using (true);

drop policy if exists "Public read access on donations" on public.donations;
create policy "Public read access on donations"
    on public.donations for select using (true);

drop policy if exists "Public read access on reservations" on public.reservations;
create policy "Public read access on reservations"
    on public.reservations for select using (true);

drop policy if exists "Public read access on activities" on public.activities;
create policy "Public read access on activities"
    on public.activities for select using (true);

-- Write Policies (any authenticated user can post donations, reserve food, and update pickups)
drop policy if exists "Users can update own profile" on public.profiles;
create policy "Users can update own profile"
    on public.profiles for update to authenticated using (auth.uid() = id);

drop policy if exists "Authenticated users can post donations" on public.donations;
create policy "Authenticated users can post donations"
    on public.donations for insert to authenticated with check (true);

drop policy if exists "Authenticated users can update donations" on public.donations;
create policy "Authenticated users can update donations"
    on public.donations for update to authenticated using (true);

drop policy if exists "Authenticated users can create reservations" on public.reservations;
create policy "Authenticated users can create reservations"
    on public.reservations for insert to authenticated with check (true);

drop policy if exists "Authenticated users can update reservations" on public.reservations;
create policy "Authenticated users can update reservations"
    on public.reservations for update to authenticated using (true);

drop policy if exists "Authenticated users can insert activities" on public.activities;
create policy "Authenticated users can insert activities"
    on public.activities for insert to authenticated with check (true);

-- Seed initial sample donations (only if donations table is empty)
do $$
begin
    if not exists (select 1 from public.donations limit 1) then
        insert into public.donations (title, donor_name, donor_type, category, portions_total, portions_available, distance_miles, pickup_window, pickup_address, image_url, description, dietary_tags, allergen_info, status, expires_at)
        values
        ('Artisan bread & pastries', 'The Mill Bakery', 'Bakery', 'Bakery', 8, 8, 0.8, 'Pickup Today, 4–6 PM', '128 Gen. Maxilom Ave, Cebu City, Cebu', 'https://images.unsplash.com/photo-1509440159596-0249088772ff?auto=format&fit=crop&w=800&q=80', 'Freshly baked organic sourdough loaves, rustic baguettes, and assorted croissants.', array['Vegetarian', 'Dairy-Free'], 'Contains wheat/gluten', 'Available', now() + interval '1 day'),
        ('Seasonal vegetable box', 'Green Basket Market', 'Grocery Store', 'Produce', 12, 12, 1.2, 'Pickup Today, 3–5 PM', '45 Gorordo Ave, Lahug, Cebu City, Cebu', 'https://images.unsplash.com/photo-1610348725531-843dff563e2c?auto=format&fit=crop&w=800&q=80', 'Crisp organic carrots, heirloom bell peppers, leafy kale, cherry tomatoes.', array['100% Vegan', 'Organic', 'Gluten-Free'], 'None', 'Available', now() + interval '1 day'),
        ('Wholesome lunch bowls', 'Harvest Kitchen', 'Restaurant', 'PreparedMeals', 6, 6, 0.5, 'Pickup Today, 2–4 PM', 'IT Park, Apas, Cebu City, Cebu', 'https://images.unsplash.com/photo-1546069901-ba9599a7e63c?auto=format&fit=crop&w=800&q=80', 'Nutrient-packed warm quinoa bowls topped with roasted butternut squash and spiced chickpeas.', array['Vegetarian', 'Nut-Free', 'Halal-friendly'], 'Contains sesame', 'Available', now() + interval '1 day');
    end if;
end $$;
