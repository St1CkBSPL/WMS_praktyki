using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Data.SqlClient;
using SystemWMS.Components;
using SystemWMS.Data;
using SystemWMS.Endpoints;
using SystemWMS.Services;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Server=(localdb)\\MSSQLLocalDB;Database=SystemWmsDevDbV3;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;";

await EnsureDatabaseExistsAsync(connectionString);

builder.Services.AddDbContextFactory<WmsDbContext>(options =>
    options
        .UseSqlServer(connectionString)
        .ConfigureWarnings(warnings =>
            warnings.Ignore(RelationalEventId.PendingModelChangesWarning)));
builder.Services.AddScoped<IWarehouseScanService, WarehouseScanService>();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("StartupMigration");
    logger.LogInformation("Uzywany SQL connection string: {ConnectionString}", connectionString);
    try
    {
        var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<WmsDbContext>>();
        await using var db = await dbFactory.CreateDbContextAsync();
        await EnsureWarehouseSchemaAsync(db);
        await db.Database.MigrateAsync();
        await AssignExistingPartsToWarehousesAsync(db);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Migracja bazy nie powiodla sie. Proba fallback do EnsureCreated.");
        try
        {
            var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<WmsDbContext>>();
            await using var db = await dbFactory.CreateDbContextAsync();
            await db.Database.EnsureCreatedAsync();
            logger.LogWarning("Zastosowano fallback EnsureCreatedAsync().");
        }
        catch (Exception ensureEx)
        {
            logger.LogError(ensureEx, "Fallback EnsureCreatedAsync() rowniez nie powiodl sie.");
        }

        if (!app.Environment.IsDevelopment())
        {
            throw;
        }
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapPartsEndpoints();
app.MapWarehouseScanEndpoints();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

static async Task EnsureWarehouseSchemaAsync(WmsDbContext db)
{
    const string sql =
        """
        IF OBJECT_ID(N'[dbo].[Magazyny]', N'U') IS NULL
        BEGIN
            CREATE TABLE [dbo].[Magazyny]
            (
                [Id] int IDENTITY(1,1) NOT NULL,
                [Nazwa] nvarchar(100) NOT NULL,
                CONSTRAINT [PK_Magazyny] PRIMARY KEY ([Id])
            );
        END;

        IF NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE [name] = N'IX_Magazyny_Nazwa'
              AND [object_id] = OBJECT_ID(N'[dbo].[Magazyny]'))
        BEGIN
            CREATE UNIQUE INDEX [IX_Magazyny_Nazwa]
                ON [dbo].[Magazyny] ([Nazwa]);
        END;

        IF NOT EXISTS (SELECT 1 FROM [dbo].[Magazyny] WHERE [Nazwa] = N'Magazyn A')
            INSERT INTO [dbo].[Magazyny] ([Nazwa]) VALUES (N'Magazyn A');
        IF NOT EXISTS (SELECT 1 FROM [dbo].[Magazyny] WHERE [Nazwa] = N'Magazyn B')
            INSERT INTO [dbo].[Magazyny] ([Nazwa]) VALUES (N'Magazyn B');
        IF NOT EXISTS (SELECT 1 FROM [dbo].[Magazyny] WHERE [Nazwa] = N'Magazyn C')
            INSERT INTO [dbo].[Magazyny] ([Nazwa]) VALUES (N'Magazyn C');

        IF COL_LENGTH(N'dbo.Czesci', N'MagazynId') IS NULL
            ALTER TABLE [dbo].[Czesci] ADD [MagazynId] int NULL;

        UPDATE [dbo].[Czesci]
        SET [MagazynId] = CASE
            WHEN [LokalizacjaMagazyn] LIKE N'B%' THEN
                (SELECT [Id] FROM [dbo].[Magazyny] WHERE [Nazwa] = N'Magazyn B')
            WHEN [LokalizacjaMagazyn] LIKE N'C%' THEN
                (SELECT [Id] FROM [dbo].[Magazyny] WHERE [Nazwa] = N'Magazyn C')
            ELSE
                (SELECT [Id] FROM [dbo].[Magazyny] WHERE [Nazwa] = N'Magazyn A')
        END
        WHERE [MagazynId] IS NULL;

        IF NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE [name] = N'IX_Czesci_MagazynId'
              AND [object_id] = OBJECT_ID(N'[dbo].[Czesci]'))
        BEGIN
            CREATE INDEX [IX_Czesci_MagazynId]
                ON [dbo].[Czesci] ([MagazynId]);
        END;

        IF NOT EXISTS (
            SELECT 1 FROM sys.foreign_keys
            WHERE [name] = N'FK_Czesci_Magazyny_MagazynId')
        BEGIN
            ALTER TABLE [dbo].[Czesci] WITH CHECK
                ADD CONSTRAINT [FK_Czesci_Magazyny_MagazynId]
                FOREIGN KEY ([MagazynId]) REFERENCES [dbo].[Magazyny] ([Id])
                ON DELETE SET NULL;
        END;

        IF OBJECT_ID(N'[dbo].[__EFMigrationsHistory]', N'U') IS NULL
        BEGIN
            CREATE TABLE [dbo].[__EFMigrationsHistory]
            (
                [MigrationId] nvarchar(150) NOT NULL,
                [ProductVersion] nvarchar(32) NOT NULL,
                CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
            );
        END;

        IF NOT EXISTS (
            SELECT 1 FROM [dbo].[__EFMigrationsHistory]
            WHERE [MigrationId] = N'20260710135000_AddWarehouses')
        BEGIN
            INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
            VALUES (N'20260710135000_AddWarehouses', N'10.0.9');
        END;
        """;

    await db.Database.ExecuteSqlRawAsync(sql);
}

static async Task AssignExistingPartsToWarehousesAsync(WmsDbContext db)
{
    var warehouses = await db.Magazyny.ToListAsync();

    async Task<int> GetOrCreateWarehouseIdAsync(string name)
    {
        var warehouse = warehouses.FirstOrDefault(m => m.Nazwa == name);
        if (warehouse is not null)
        {
            return warehouse.Id;
        }

        warehouse = new SystemWMS.Models.Magazyn { Nazwa = name };
        db.Magazyny.Add(warehouse);
        await db.SaveChangesAsync();
        warehouses.Add(warehouse);
        return warehouse.Id;
    }

    var warehouseAId = await GetOrCreateWarehouseIdAsync("Magazyn A");
    var warehouseBId = await GetOrCreateWarehouseIdAsync("Magazyn B");
    var warehouseCId = await GetOrCreateWarehouseIdAsync("Magazyn C");

    await db.Czesci
        .Where(c => c.MagazynId == null
            && c.LokalizacjaMagazyn != null
            && EF.Functions.Like(c.LokalizacjaMagazyn, "B%"))
        .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.MagazynId, warehouseBId));

    await db.Czesci
        .Where(c => c.MagazynId == null
            && c.LokalizacjaMagazyn != null
            && EF.Functions.Like(c.LokalizacjaMagazyn, "C%"))
        .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.MagazynId, warehouseCId));

    await db.Czesci
        .Where(c => c.MagazynId == null)
        .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.MagazynId, warehouseAId));
}

static async Task EnsureDatabaseExistsAsync(string connectionString)
{
    var builder = new SqlConnectionStringBuilder(connectionString);
    var databaseName = builder.InitialCatalog;
    if (string.IsNullOrWhiteSpace(databaseName))
    {
        return;
    }

    builder.InitialCatalog = "master";
    if (!string.IsNullOrWhiteSpace(builder.AttachDBFilename))
    {
        builder.AttachDBFilename = string.Empty;
    }

    await using var connection = new SqlConnection(builder.ConnectionString);
    await connection.OpenAsync();
    await using var command = connection.CreateCommand();
    command.CommandText = "IF DB_ID(@db) IS NULL EXEC('CREATE DATABASE [' + @db + ']')";
    command.Parameters.AddWithValue("@db", databaseName);
    await command.ExecuteNonQueryAsync();
}
