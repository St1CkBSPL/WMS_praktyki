using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SystemWMS.Data;
using SystemWMS.Models;

namespace SystemWMS.Services
{
    public interface IWarehouseScanService
    {
        Task<WarehouseScanResult> ProcessScanAsync(WarehouseScanRequest request, CancellationToken cancellationToken = default);
        Task<BulkWarehouseReceiptResult> ProcessBulkReceiptAsync(BulkWarehouseReceiptRequest request, CancellationToken cancellationToken = default);
        Task<BulkWarehouseReceiptResult> ProcessBulkOperationAsync(BulkWarehouseReceiptRequest request, CancellationToken cancellationToken = default);
    }

    public sealed class WarehouseScanService : IWarehouseScanService
    {
        private const string Przyjecie = "PRZYJECIE";
        private const string Wydanie = "WYDANIE";

        private readonly IDbContextFactory<WmsDbContext> dbFactory;

        public WarehouseScanService(IDbContextFactory<WmsDbContext> dbFactory)
        {
            this.dbFactory = dbFactory;
        }

        public async Task<WarehouseScanResult> ProcessScanAsync(WarehouseScanRequest request, CancellationToken cancellationToken = default)
        {
            var barcode = request.KodKreskowy?.Trim();
            var operation = NormalizeOperation(request.TrybOperacji);

            if (string.IsNullOrWhiteSpace(barcode))
            {
                return WarehouseScanResult.BadRequest("Kod kreskowy jest wymagany.");
            }

            if (operation is not Przyjecie and not Wydanie)
            {
                return WarehouseScanResult.BadRequest("Nieprawidłowy tryb operacji. Dozwolone: PRZYJĘCIE lub WYDANIE.");
            }

            await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
            var part = await db.Czesci.FirstOrDefaultAsync(c => c.Sku == barcode, cancellationToken);
            if (part is null)
            {
                return WarehouseScanResult.NotFound($"Nie znaleziono produktu dla kodu: {barcode}.");
            }

            var before = part.IloscNaStanie.GetValueOrDefault(0);
            var after = before;
            var movementType = operation == Przyjecie ? "Przyjecie" : "Wydanie";

            if (operation == Przyjecie)
            {
                after = before + 1;
            }
            else
            {
                if (before <= 0)
                {
                    return WarehouseScanResult.BadRequest($"Brak towaru na magazynie: {part.Nazwa}.");
                }

                after = before - 1;
            }

            part.IloscNaStanie = after;

            db.RuchyMagazynowe.Add(new RuchMagazynowy
            {
                CzescId = part.Id,
                NazwaCzesci = part.Nazwa,
                TypRuchu = movementType,
                Ilosc = 1,
                IloscPrzed = before,
                IloscPo = after,
                DataUtc = DateTime.UtcNow,
                Uwagi = $"Skan kodu: {barcode}"
            });

            await db.SaveChangesAsync(cancellationToken);

            return WarehouseScanResult.Ok(new WarehouseScanResponse
            {
                Success = true,
                Message = operation == Przyjecie
                    ? $"Przyjęto 1 szt.: {part.Nazwa}."
                    : $"Wydano 1 szt.: {part.Nazwa}.",
                CzescId = part.Id,
                Nazwa = part.Nazwa,
                Sku = part.Sku,
                IloscNaStanie = after,
                TrybOperacji = operation
            });
        }

        public async Task<BulkWarehouseReceiptResult> ProcessBulkReceiptAsync(
            BulkWarehouseReceiptRequest request,
            CancellationToken cancellationToken = default)
        {
            request.TrybOperacji = Przyjecie;
            return await ProcessBulkOperationAsync(request, cancellationToken);
        }

        public async Task<BulkWarehouseReceiptResult> ProcessBulkOperationAsync(
            BulkWarehouseReceiptRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request.Pozycje is null || request.Pozycje.Count == 0)
            {
                return BulkWarehouseReceiptResult.BadRequest("Lista operacji hurtowej jest pusta.");
            }

            var operation = NormalizeOperation(request.TrybOperacji);
            if (operation is not Przyjecie and not Wydanie)
            {
                return BulkWarehouseReceiptResult.BadRequest("Nieprawidłowy tryb operacji hurtowej.");
            }

            var quantitiesBySku = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in request.Pozycje)
            {
                var sku = item.KodKreskowy?.Trim();
                if (string.IsNullOrWhiteSpace(sku) || item.Ilosc <= 0)
                {
                    return BulkWarehouseReceiptResult.BadRequest("Każda pozycja musi mieć kod SKU i ilość większą od zera.");
                }

                if (quantitiesBySku.TryGetValue(sku, out var currentQuantity)
                    && currentQuantity > int.MaxValue - item.Ilosc)
                {
                    return BulkWarehouseReceiptResult.BadRequest($"Ilość dla kodu {sku} przekracza dozwolony zakres.");
                }

                quantitiesBySku[sku] = currentQuantity + item.Ilosc;
            }

            await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
            var requestedSkus = quantitiesBySku.Keys.ToList();
            var parts = await db.Czesci
                .Where(c => requestedSkus.Contains(c.Sku))
                .ToListAsync(cancellationToken);

            var partsBySku = parts.ToDictionary(c => c.Sku, StringComparer.OrdinalIgnoreCase);
            var missingSkus = requestedSkus
                .Where(sku => !partsBySku.ContainsKey(sku))
                .OrderBy(sku => sku)
                .ToList();

            if (missingSkus.Count > 0)
            {
                return BulkWarehouseReceiptResult.BadRequest(
                    $"Nie znaleziono części dla kodów: {string.Join(", ", missingSkus)}. Nie zapisano żadnych zmian.");
            }

            if (operation == Wydanie)
            {
                var insufficientParts = quantitiesBySku
                    .Where(item => partsBySku[item.Key].IloscNaStanie.GetValueOrDefault(0) < item.Value)
                    .Select(item => $"{item.Key} (dostępne: {partsBySku[item.Key].IloscNaStanie.GetValueOrDefault(0)}, wymagane: {item.Value})")
                    .OrderBy(item => item)
                    .ToList();

                if (insufficientParts.Count > 0)
                {
                    return BulkWarehouseReceiptResult.BadRequest(
                        $"Brak wystarczającego stanu dla: {string.Join(", ", insufficientParts)}. Nie zapisano żadnych zmian.");
                }
            }

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var totalQuantity = 0;

            try
            {
                foreach (var (sku, quantity) in quantitiesBySku)
                {
                    var part = partsBySku[sku];
                    var before = part.IloscNaStanie.GetValueOrDefault(0);
                    var after = operation == Przyjecie
                        ? checked(before + quantity)
                        : before - quantity;
                    totalQuantity = checked(totalQuantity + quantity);
                    part.IloscNaStanie = after;

                    db.RuchyMagazynowe.Add(new RuchMagazynowy
                    {
                        CzescId = part.Id,
                        NazwaCzesci = part.Nazwa,
                        TypRuchu = operation == Przyjecie ? "Przyjecie" : "Wydanie",
                        Ilosc = quantity,
                        IloscPrzed = before,
                        IloscPo = after,
                        DataUtc = DateTime.UtcNow,
                        Uwagi = $"{(operation == Przyjecie ? "Przyjęcie" : "Wydanie")} hurtowe, SKU: {sku}"
                    });
                }

                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (OverflowException)
            {
                await transaction.RollbackAsync(cancellationToken);
                return BulkWarehouseReceiptResult.BadRequest("Łączna ilość przekracza dozwolony zakres.");
            }

            return BulkWarehouseReceiptResult.Ok(new BulkWarehouseReceiptResponse
            {
                Success = true,
                Message = $"Zatwierdzono {(operation == Przyjecie ? "przyjęcie" : "wydanie")} {totalQuantity} części w {quantitiesBySku.Count} pozycjach.",
                LacznaIlosc = totalQuantity,
                LiczbaPozycji = quantitiesBySku.Count
            });
        }

        private static string NormalizeOperation(string? operation)
        {
            var normalized = (operation ?? string.Empty).Trim().ToUpperInvariant();
            return normalized.Replace("Ę", "E");
        }
    }

    public sealed class WarehouseScanResult
    {
        private WarehouseScanResult(int statusCode, WarehouseScanResponse response)
        {
            StatusCode = statusCode;
            Response = response;
        }

        public int StatusCode { get; }

        public WarehouseScanResponse Response { get; }

        public static WarehouseScanResult Ok(WarehouseScanResponse response) => new(StatusCodes.Status200OK, response);

        public static WarehouseScanResult BadRequest(string message) => Error(StatusCodes.Status400BadRequest, message);

        public static WarehouseScanResult NotFound(string message) => Error(StatusCodes.Status404NotFound, message);

        private static WarehouseScanResult Error(int statusCode, string message) => new(statusCode, new WarehouseScanResponse
        {
            Success = false,
            Message = message
        });
    }

    public sealed class BulkWarehouseReceiptResult
    {
        private BulkWarehouseReceiptResult(int statusCode, BulkWarehouseReceiptResponse response)
        {
            StatusCode = statusCode;
            Response = response;
        }

        public int StatusCode { get; }

        public BulkWarehouseReceiptResponse Response { get; }

        public static BulkWarehouseReceiptResult Ok(BulkWarehouseReceiptResponse response) =>
            new(StatusCodes.Status200OK, response);

        public static BulkWarehouseReceiptResult BadRequest(string message) =>
            new(StatusCodes.Status400BadRequest, new BulkWarehouseReceiptResponse
            {
                Success = false,
                Message = message
            });
    }
}
