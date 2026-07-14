using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SystemWMS.Models;
using SystemWMS.Services;

namespace SystemWMS.Endpoints
{
    public static class WarehouseScanEndpoints
    {
        public static IEndpointRouteBuilder MapWarehouseScanEndpoints(this IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/warehouse/scan", async (
                WarehouseScanRequest request,
                IWarehouseScanService scanService,
                CancellationToken cancellationToken) =>
            {
                var result = await scanService.ProcessScanAsync(request, cancellationToken);
                return Results.Json(result.Response, statusCode: result.StatusCode);
            });

            endpoints.MapPost("/api/warehouse/scan/bulk-receipt", async (
                BulkWarehouseReceiptRequest request,
                IWarehouseScanService scanService,
                CancellationToken cancellationToken) =>
            {
                var result = await scanService.ProcessBulkReceiptAsync(request, cancellationToken);
                return Results.Json(result.Response, statusCode: result.StatusCode);
            });

            endpoints.MapPost("/api/warehouse/scan/bulk", async (
                BulkWarehouseReceiptRequest request,
                IWarehouseScanService scanService,
                CancellationToken cancellationToken) =>
            {
                var result = await scanService.ProcessBulkOperationAsync(request, cancellationToken);
                return Results.Json(result.Response, statusCode: result.StatusCode);
            });

            return endpoints;
        }
    }
}
