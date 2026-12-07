# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["FoodAid.csproj", "./"]
RUN dotnet restore "FoodAid.csproj"

COPY . .
RUN dotnet publish "FoodAid.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .
RUN mkdir -p wwwroot/uploads .aspnet-keys

EXPOSE 8080
ENTRYPOINT ["dotnet", "FoodAid.dll"]
