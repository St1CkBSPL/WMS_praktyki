using Microsoft.EntityFrameworkCore;
using SystemWMS.Data;
using SystemWMS.Services;

namespace SystemWMS.Endpoints
{
    public static class PartsEndpoints
    {
        public static IEndpointRouteBuilder MapPartsEndpoints(this IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/parts", async (
                int? magazyn_id,
                IDbContextFactory<WmsDbContext> dbFactory,
                CancellationToken cancellationToken) =>
            {
                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

                if (magazyn_id.HasValue
                    && !await db.Magazyny.AnyAsync(m => m.Id == magazyn_id.Value, cancellationToken))
                {
                    return Results.NotFound(new { message = "Nie znaleziono wskazanego magazynu." });
                }

                var query = db.Czesci.AsNoTracking();
                if (magazyn_id.HasValue)
                {
                    query = query.Where(c => c.MagazynId == magazyn_id.Value);
                }

                var parts = await query
                    .OrderBy(c => c.Nazwa)
                    .Select(c => new
                    {
                        c.Id,
                        c.Nazwa,
                        c.Sku,
                        c.Kategoria,
                        c.IloscNaStanie,
                        c.MinLevel,
                        c.LokalizacjaMagazyn,
                        c.MagazynId,
                        MagazynNazwa = c.Magazyn == null ? null : c.Magazyn.Nazwa
                    })
                    .ToListAsync(cancellationToken);

                return Results.Ok(parts);
            });

            endpoints.MapGet("/api/parts/{id:int}/label", async (
                int id,
                IDbContextFactory<WmsDbContext> dbFactory,
                CancellationToken cancellationToken) =>
            {
                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
                var part = await db.Czesci
                    .AsNoTracking()
                    .Include(c => c.Magazyn)
                    .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

                if (part is null)
                {
                    return Results.NotFound();
                }

                try
                {
                    var pdf = PartLabelPdfGenerator.Generate(
                        part.Nazwa,
                        part.Sku,
                        part.Magazyn?.Nazwa,
                        part.LokalizacjaMagazyn);

                    var safeSku = new string(part.Sku
                        .Where(character => char.IsLetterOrDigit(character) || character is '-' or '_')
                        .ToArray());
                    var fileName = $"etykieta-{(safeSku.Length == 0 ? part.Id : safeSku)}.pdf";

                    return Results.File(pdf, "application/pdf", fileName);
                }
                catch (ArgumentException exception)
                {
                    return Results.BadRequest(new { message = exception.Message });
                }
            });

            return endpoints;
        }
    }
}
