using Microsoft.EntityFrameworkCore;
using StockManager.Data;
using StockManager.Models;

namespace StockManager.Services
{
    /// <summary>
    /// Provides reporting and analytics operations for the warehouse
    /// inventory system. This service generates various reports including
    /// stock balance summaries, movement history reports filtered by date
    /// range, and low stock alert reports. Reports are read-only operations
    /// that do not modify any data in the database.
    /// </summary>
    public class ReportService
    {
        #region Private Fields

        /// <summary>
        /// The factory used to create scoped instances of the database context.
        /// </summary>
        private readonly IDbContextFactory<StockDbContext> _contextFactory;

        #endregion

        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ReportService"/> class
        /// with the specified database context factory.
        /// </summary>
        /// <param name="contextFactory">
        /// The factory used to create instances of <see cref="StockDbContext"/>
        /// for database operations.
        /// </param>
        public ReportService(IDbContextFactory<StockDbContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        #endregion

        #region Stock Balance Report

        /// <summary>
        /// Generates a comprehensive stock balance report containing all products
        /// in the system along with their current stock levels, unit prices,
        /// and total inventory values. Products are grouped by category and
        /// ordered alphabetically by name within each category.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains a list of <see cref="StockBalanceReportItem"/> objects,
        /// each representing a single product's stock balance information.
        /// </returns>
        public async Task<List<StockBalanceReportItem>> GetStockBalanceReportAsync()
        {
            using var context = await _contextFactory.CreateDbContextAsync();

            var products = await context.Products
                .Include(product => product.Category)
                .OrderBy(product => product.Category!.Name)
                .ThenBy(product => product.Name)
                .ToListAsync();

            return products.Select(product => new StockBalanceReportItem
            {
                ProductId = product.Id,
                ProductSKU = product.SKU,
                ProductName = product.Name,
                CategoryName = product.Category?.Name ?? "Uncategorized",
                CurrentStock = product.CurrentStock,
                MinimumStock = product.MinimumStock,
                UnitPrice = product.UnitPrice,
                TotalValue = product.CurrentStock * product.UnitPrice,
                IsLowStock = product.CurrentStock <= product.MinimumStock
            }).ToList();
        }

        #endregion

        #region Movement Report

        /// <summary>
        /// Generates a stock movement report for the specified date range.
        /// The report includes all intake, dispatch, and adjustment movements
        /// that occurred within the date range, along with product details
        /// and movement metadata.
        /// </summary>
        /// <param name="startDate">
        /// The start of the date range (inclusive) for the report.
        /// </param>
        /// <param name="endDate">
        /// The end of the date range (inclusive) for the report.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains a list of <see cref="MovementReportItem"/> objects,
        /// each representing a single stock movement within the date range.
        /// </returns>
        public async Task<List<MovementReportItem>> GetMovementReportAsync(
            DateTime startDate,
            DateTime endDate)
        {
            using var context = await _contextFactory.CreateDbContextAsync();

            var movements = await context.StockMovements
                .Include(movement => movement.Product)
                .Where(movement =>
                    movement.CreatedAt >= startDate &&
                    movement.CreatedAt <= endDate)
                .OrderByDescending(movement => movement.CreatedAt)
                .ToListAsync();

            return movements.Select(movement => new MovementReportItem
            {
                MovementId = movement.Id,
                ProductSKU = movement.Product?.SKU ?? "Unknown",
                ProductName = movement.Product?.Name ?? "Unknown",
                MovementType = movement.Type,
                Quantity = movement.Quantity,
                Reference = movement.Reference,
                Notes = movement.Notes,
                CreatedAt = movement.CreatedAt,
                CreatedBy = movement.CreatedBy
            }).ToList();
        }

        #endregion

        #region Low Stock Alert Report

        /// <summary>
        /// Generates a low stock alert report containing all products
        /// whose current stock level is at or below their configured
        /// minimum stock threshold. The report is ordered by urgency,
        /// with the most critically understocked products listed first.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains a list of <see cref="LowStockAlertReportItem"/> objects,
        /// each representing a product that requires restocking attention.
        /// </returns>
        public async Task<List<LowStockAlertReportItem>> GetLowStockAlertReportAsync()
        {
            using var context = await _contextFactory.CreateDbContextAsync();

            var lowStockProducts = await context.Products
                .Include(product => product.Category)
                .Where(product => product.CurrentStock <= product.MinimumStock)
                .OrderBy(product => product.CurrentStock - product.MinimumStock)
                .ToListAsync();

            return lowStockProducts.Select(product => new LowStockAlertReportItem
            {
                ProductId = product.Id,
                ProductSKU = product.SKU,
                ProductName = product.Name,
                CategoryName = product.Category?.Name ?? "Uncategorized",
                CurrentStock = product.CurrentStock,
                MinimumStock = product.MinimumStock,
                Deficit = product.MinimumStock - product.CurrentStock,
                UnitPrice = product.UnitPrice,
                RestockCost = (product.MinimumStock - product.CurrentStock) * product.UnitPrice
            }).ToList();
        }

        #endregion
    }

    #region Report Data Transfer Objects

    /// <summary>
    /// Represents a single row in the stock balance report,
    /// containing product identification, current stock information,
    /// and computed inventory valuation data.
    /// </summary>
    public class StockBalanceReportItem
    {
        /// <summary>Gets or sets the product's unique identifier.</summary>
        public int ProductId { get; set; }

        /// <summary>Gets or sets the product's SKU code.</summary>
        public string ProductSKU { get; set; } = string.Empty;

        /// <summary>Gets or sets the product's display name.</summary>
        public string ProductName { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the product's category.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the current quantity in stock.</summary>
        public int CurrentStock { get; set; }

        /// <summary>Gets or sets the minimum stock threshold.</summary>
        public int MinimumStock { get; set; }

        /// <summary>Gets or sets the unit price of the product.</summary>
        public decimal UnitPrice { get; set; }

        /// <summary>Gets or sets the total inventory value (CurrentStock x UnitPrice).</summary>
        public decimal TotalValue { get; set; }

        /// <summary>Gets or sets whether this product is at or below minimum stock.</summary>
        public bool IsLowStock { get; set; }
    }

    /// <summary>
    /// Represents a single row in the stock movement report,
    /// containing movement details and associated product information.
    /// </summary>
    public class MovementReportItem
    {
        /// <summary>Gets or sets the movement's unique identifier.</summary>
        public int MovementId { get; set; }

        /// <summary>Gets or sets the associated product's SKU code.</summary>
        public string ProductSKU { get; set; } = string.Empty;

        /// <summary>Gets or sets the associated product's display name.</summary>
        public string ProductName { get; set; } = string.Empty;

        /// <summary>Gets or sets the type of stock movement.</summary>
        public StockMovementType MovementType { get; set; }

        /// <summary>Gets or sets the movement quantity (positive for intake, negative for dispatch).</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets the external reference associated with the movement.</summary>
        public string? Reference { get; set; }

        /// <summary>Gets or sets any notes associated with the movement.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the date and time when the movement was recorded.</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets the user who recorded the movement.</summary>
        public string? CreatedBy { get; set; }
    }

    /// <summary>
    /// Represents a single row in the low stock alert report,
    /// containing product information, stock deficit details,
    /// and estimated restocking cost.
    /// </summary>
    public class LowStockAlertReportItem
    {
        /// <summary>Gets or sets the product's unique identifier.</summary>
        public int ProductId { get; set; }

        /// <summary>Gets or sets the product's SKU code.</summary>
        public string ProductSKU { get; set; } = string.Empty;

        /// <summary>Gets or sets the product's display name.</summary>
        public string ProductName { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the product's category.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the current quantity in stock.</summary>
        public int CurrentStock { get; set; }

        /// <summary>Gets or sets the minimum stock threshold.</summary>
        public int MinimumStock { get; set; }

        /// <summary>Gets or sets the deficit (MinimumStock - CurrentStock).</summary>
        public int Deficit { get; set; }

        /// <summary>Gets or sets the unit price of the product.</summary>
        public decimal UnitPrice { get; set; }

        /// <summary>Gets or sets the estimated cost to restock to minimum level.</summary>
        public decimal RestockCost { get; set; }
    }

    #endregion
}
