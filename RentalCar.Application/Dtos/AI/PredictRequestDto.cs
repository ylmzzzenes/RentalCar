using System.Text.Json.Serialization;

namespace RentalCar.Application.Dtos.AI
{
    public class PredictRequestDto
    {
        [JsonPropertyName("id")]
        public string? id { get; set; }

        [JsonPropertyName("brand")]
        public string? brand { get; set; }

        [JsonPropertyName("model")]
        public string? model { get; set; }

        [JsonPropertyName("series")]
        public string? series { get; set; }

        [JsonPropertyName("version")]
        public string? version { get; set; }

        [JsonPropertyName("year")]
        public int? year { get; set; }

        [JsonPropertyName("kilometer")]
        public double? kilometer { get; set; }

        [JsonPropertyName("fuel_type")]
        public string? fuel_type { get; set; }

        [JsonPropertyName("transmission")]
        public string? transmission { get; set; }

        [JsonPropertyName("body_type")]
        public string? body_type { get; set; }

        [JsonPropertyName("engine_volume")]
        public double? engine_volume { get; set; }

        [JsonPropertyName("engine_power")]
        public double? engine_power { get; set; }

        [JsonPropertyName("color")]
        public string? color { get; set; }

        [JsonPropertyName("city")]
        public string? city { get; set; }

        [JsonPropertyName("seller_type")]
        public string? seller_type { get; set; }

        [JsonPropertyName("tramer_amount")]
        public double? tramer_amount { get; set; }

        [JsonPropertyName("photo_count")]
        public int? photo_count { get; set; }

        [JsonPropertyName("description")]
        public string? description { get; set; }

        [JsonPropertyName("price")]
        public double? price { get; set; }

        [JsonPropertyName("paint_changed_parts")]
        public double? paint_changed_parts { get; set; }

        [JsonPropertyName("painted_parts_count")]
        public double? painted_parts_count { get; set; }

        public string marka { get; set; } = "Bilinmiyor";
        public string model_adi { get; set; } = "Bilinmiyor";
        public string paket { get; set; } = "Standard";
        public string motor_kodu { get; set; } = "Benzin";
        public string cekis { get; set; } = "FWD";
        public string sanziman_kodu { get; set; } = "AT";
        public string vites { get; set; } = "Manuel";
        public string yakitTuru { get; set; } = "Benzin";
        public string renk { get; set; } = "Bilinmiyor";
        public int yil { get; set; }
        public int kilometre { get; set; }
        public int vergi { get; set; }
        public double lt_100km { get; set; }
        public double motorHacmi { get; set; }
        public string? sehir { get; set; }
        public string? kasaTipi { get; set; }
        public string? donanimSeviyesi { get; set; }
        public int? hasarKaydi { get; set; }
        public string? degisenBoyanan { get; set; }
        public int? servisGecmisi { get; set; }

        public int? motorGuc_hp { get; set; }
        public int? tork_nm { get; set; }
        public int? sahipSayisi { get; set; }
    }
}
