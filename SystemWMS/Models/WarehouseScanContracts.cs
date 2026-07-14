using System.Text.Json.Serialization;

namespace SystemWMS.Models
{
    public sealed class WarehouseScanRequest
    {
        [JsonPropertyName("kod_kreskowy")]
        public string KodKreskowy { get; set; } = string.Empty;

        [JsonPropertyName("tryb_operacji")]
        public string TrybOperacji { get; set; } = string.Empty;
    }

    public sealed class WarehouseScanResponse
    {
        public bool Success { get; set; }

        public string Message { get; set; } = string.Empty;

        public int CzescId { get; set; }

        public string Nazwa { get; set; } = string.Empty;

        public string Sku { get; set; } = string.Empty;

        public int IloscNaStanie { get; set; }

        public string TrybOperacji { get; set; } = string.Empty;
    }

    public sealed class BulkWarehouseReceiptRequest
    {
        [JsonPropertyName("tryb_operacji")]
        public string TrybOperacji { get; set; } = "PRZYJECIE";

        [JsonPropertyName("pozycje")]
        public List<BulkWarehouseReceiptItemRequest> Pozycje { get; set; } = new();
    }

    public sealed class BulkWarehouseReceiptItemRequest
    {
        [JsonPropertyName("kod_kreskowy")]
        public string KodKreskowy { get; set; } = string.Empty;

        [JsonPropertyName("ilosc")]
        public int Ilosc { get; set; }
    }

    public sealed class BulkWarehouseReceiptResponse
    {
        public bool Success { get; set; }

        public string Message { get; set; } = string.Empty;

        public int LacznaIlosc { get; set; }

        public int LiczbaPozycji { get; set; }
    }
}
