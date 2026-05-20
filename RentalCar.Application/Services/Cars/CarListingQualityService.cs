using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;
using RentalCar.Domain.Entities;

namespace RentalCar.Application.Services.Cars;

public sealed class CarListingQualityService : ICarListingQualityService
{
    public Task<CarListingQualityResult> AnalyzeAsync(Car car, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(car);

        var titleScore = ScoreTitle(car);
        var descriptionScore = ScoreDescription(car);
        var priceScore = ScorePrice(car);
        var imageScore = ScoreImages(car);
        var detailScore = ScoreDetailRichness(car);

        var overall = (int)Math.Round((titleScore + descriptionScore + priceScore + imageScore + detailScore) / 5.0);
        var (label, labelTr) = MapQualityLabel(overall);
        var suggestions = BuildSuggestions(car, titleScore, descriptionScore, priceScore, imageScore, detailScore);

        return Task.FromResult(new CarListingQualityResult
        {
            OverallScore = overall,
            TitleScore = titleScore,
            DescriptionScore = descriptionScore,
            PriceScore = priceScore,
            ImageScore = imageScore,
            DetailRichnessScore = detailScore,
            QualityLabel = label,
            QualityLabelTr = labelTr,
            Suggestions = suggestions
        });
    }

    private static int ScoreTitle(Car car)
    {
        var brand = car.CatalogBrand ?? car.Brand;
        var model = car.Model ?? car.CatalogModelName;
        if (string.IsNullOrWhiteSpace(brand) || string.IsNullOrWhiteSpace(model)) return 35;
        if (brand.Length < 2 || model.Length < 2) return 55;
        return 85;
    }

    private static int ScoreDescription(Car car)
    {
        var len = (car.FullDescription?.Length ?? 0) + (car.ShortDescription?.Length ?? 0);
        if (len >= 200) return 90;
        if (len >= 80) return 70;
        if (len >= 20) return 50;
        return 30;
    }

    private static int ScorePrice(Car car)
    {
        if (car.ListedPrice is > 0 && car.PredictedPriceMid is > 0) return 85;
        if (car.ListedPrice is > 0) return 65;
        return 25;
    }

    private static int ScoreImages(Car car)
    {
        var count = car.ImageUrls?.Count(x => !string.IsNullOrWhiteSpace(x)) ?? 0;
        return count switch { >= 5 => 95, >= 3 => 80, >= 1 => 60, _ => 20 };
    }

    private static int ScoreDetailRichness(Car car)
    {
        var filled = 0;
        if (car.ModelYear.HasValue) filled++;
        if (car.OdometerKm.HasValue) filled++;
        if (!string.IsNullOrWhiteSpace(car.Color)) filled++;
        if (!string.IsNullOrWhiteSpace(car.City)) filled++;
        if (car.FuelType != default) filled++;
        if (car.Transmission != default) filled++;
        if (car.BodyType != default) filled++;
        if (car.EnginePowerHp.HasValue) filled++;
        return (int)Math.Round(filled / 8.0 * 100);
    }

    private static (string Label, string LabelTr) MapQualityLabel(int score) => score switch
    {
        >= 80 => ("High", "Yüksek"),
        >= 55 => ("Medium", "Orta"),
        _ => ("Low", "Düşük")
    };

    private static IReadOnlyList<string> BuildSuggestions(Car car, int title, int desc, int price, int img, int detail)
    {
        var list = new List<string>();
        if (title < 60) list.Add("Marka ve model bilgisini netleştirin.");
        if (desc < 60) list.Add("Kısa ve tam açıklama ekleyin.");
        if (price < 60) list.Add("Liste fiyatı ve tahmin fiyatlarını doldurun.");
        if (img < 60) list.Add("En az 3 kaliteli fotoğraf yükleyin.");
        if (detail < 60) list.Add("Yıl, km, yakıt, vites ve şehir alanlarını tamamlayın.");
        if (list.Count == 0) list.Add("İlan kalitesi iyi; küçük detayları güncel tutmaya devam edin.");
        return list;
    }
}
