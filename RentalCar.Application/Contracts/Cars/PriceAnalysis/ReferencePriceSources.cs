namespace RentalCar.Application.Contracts.Cars.PriceAnalysis;

public static class ReferencePriceSources
{
    public const string InsufficientData = "YETERSIZ_VERI";
    public const string MlPrediction = "ML_TAHMINI";
    public const string SimilarListingMedian = "BENZER_ILAN_MEDYAN";
    public const string WeightedMlAndMarket = "ML_VE_BENZER_ILAN_AGIRLIKLI";
    public const string StoredMlOnListing = "KAYITLI_ML_TAHMINI";
}
