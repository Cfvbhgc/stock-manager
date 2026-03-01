using Microsoft.EntityFrameworkCore;
using StockManager.Data;
using StockManager.Services;

namespace StockManager
{
    /// <summary>
    /// The main entry point for the StockManager Blazor Server application.
    /// This class configures the web application builder, registers services
    /// for dependency injection, sets up the Entity Framework Core database
    /// context with SQLite, and configures the HTTP request pipeline.
    /// </summary>
    public class Program
    {
        /// <summary>
        /// The main entry point method that configures and starts the
        /// StockManager web application. This method performs the following:
        /// <list type="bullet">
        ///   <item>Creates and configures the web application builder</item>
        ///   <item>Registers Blazor Server services and Razor Pages</item>
        ///   <item>Registers the Entity Framework Core database context factory</item>
        ///   <item>Registers application services for dependency injection</item>
        ///   <item>Ensures the SQLite database is created and seeded</item>
        ///   <item>Configures the HTTP request pipeline with error handling</item>
        /// </list>
        /// </summary>
        /// <param name="args">
        /// Command-line arguments passed to the application at startup.
        /// </param>
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            #region Service Registration

            builder.Services.AddRazorPages();
            builder.Services.AddServerSideBlazor();

            builder.Services.AddDbContextFactory<StockDbContext>(options =>
                options.UseSqlite(
                    builder.Configuration.GetConnectionString("DefaultConnection")
                        ?? "Data Source=stockmanager.db"));

            builder.Services.AddScoped<ProductService>();
            builder.Services.AddScoped<StockMovementService>();
            builder.Services.AddScoped<InventoryService>();
            builder.Services.AddScoped<ReportService>();

            #endregion

            var app = builder.Build();

            #region Database Initialization

            using (var scope = app.Services.CreateScope())
            {
                var contextFactory = scope.ServiceProvider
                    .GetRequiredService<IDbContextFactory<StockDbContext>>();
                using var context = contextFactory.CreateDbContext();
                context.Database.EnsureCreated();
            }

            #endregion

            #region HTTP Pipeline Configuration

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();

            app.MapBlazorHub();
            app.MapFallbackToPage("/_Host");

            #endregion

            app.Run();
        }
    }
}
