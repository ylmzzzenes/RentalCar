using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Infrastructure.Persistence.Context;
using System.Security.Claims;

namespace RentalCar.Controllers
{
    [Authorize]
    public class FavoritesController : Controller
    {
        private readonly RentalCarContext _context;
        private readonly ICarInteractionService _carInteractionService;

        public FavoritesController(RentalCarContext context, ICarInteractionService carInteractionService)
        {
            _context = context;
            _carInteractionService = carInteractionService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId)) return Challenge();

            var favorites = await _context.Favorites
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedOn)
                .Select(x => x.Car)
                .ToListAsync(cancellationToken);

            var ratings = await _context.CarRatings
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.ModifiedOn)
                .ToListAsync(cancellationToken);

            var ratedCarIds = ratings.Select(x => x.CarId).Distinct().ToList();
            var ratedCars = ratedCarIds.Count == 0
                ? new Dictionary<int, RentalCar.Domain.Entities.Car>()
                : await _context.Cars
                    .AsNoTracking()
                    .Where(x => ratedCarIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, cancellationToken);

            ViewBag.Ratings = ratings;
            ViewBag.RatedCars = ratedCars;

            if (favorites.Count > 0)
            {
                var favoriteIds = favorites.Select(x => x.Id).ToHashSet();
                var preferredBrands = favorites
                    .Select(x => x.CatalogBrand ?? x.Brand)
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                var preferredFuel = favorites.Select(x => x.FuelType).Distinct().ToList();
                var preferredGear = favorites.Select(x => x.Transmission).Distinct().ToList();

                var candidates = await _context.Cars
                    .AsNoTracking()
                    .Where(x => x.IsApproved && !favoriteIds.Contains(x.Id))
                    .Where(x =>
                        preferredBrands.Contains(x.CatalogBrand ?? x.Brand ?? string.Empty) ||
                        preferredFuel.Contains(x.FuelType) ||
                        preferredGear.Contains(x.Transmission))
                    .OrderByDescending(x => x.CreatedOn)
                    .Take(30)
                    .ToListAsync(cancellationToken);

                ViewBag.RecommendedCars = await _carInteractionService.RecommendFromFavoritesAsync(
                    favorites,
                    candidates,
                    6,
                    cancellationToken);
            }
            else
            {
                ViewBag.RecommendedCars = new List<RentalCar.Domain.Entities.Car>();
            }

            return View(favorites);
        }
    }
}
