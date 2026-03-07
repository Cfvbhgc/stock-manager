using Microsoft.EntityFrameworkCore;
using StockManager.Data;
using StockManager.Models;

namespace StockManager.Services
{
    /// <summary>
    /// Provides business logic operations for managing inventory checks
    /// within the warehouse inventory system. This service handles the
    /// creation of inventory audit records, comparing expected system
    /// quantities against actual physically counted quantities, and
    /// identifying discrepancies that require investigation or adjustment.
    /// </summary>
    public class InventoryService
    {
        #region Private Fields

        /// <summary>
        /// The factory used to create scoped instances of the database context.
        /// </summary>
        private readonly IDbContextFactory<StockDbContext> _contextFactory;

        #endregion

        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="InventoryService"/> class
        /// with the specified database context factory.
        /// </summary>
        /// <param name="contextFactory">
        /// The factory used to create instances of <see cref="StockDbContext"/>
        /// for database operations.
        /// </param>
        public InventoryService(IDbContextFactory<StockDbContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        #endregion

        #region Inventory Check Operations

        /// <summary>
        /// Creates a new inventory check record for the specified product.
        /// The expected quantity is automatically populated from the product's
        /// current system stock level at the time of the check. The actual
        /// quantity is the physically counted value provided by the user.
        /// </summary>
        /// <param name="productId">
        /// The unique identifier of the product being audited.
        /// </param>
        /// <param name="actualQuantity">
        /// The actual physical count of the product in the warehouse.
        /// </param>
        /// <param name="checkedBy">
        /// The name or identifier of the person who performed the count.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains the created <see cref="Inventory"/> entity with the
        /// expected quantity, actual quantity, and computed discrepancy.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the specified product does not exist.
        /// </exception>
        public async Task<Inventory> CreateInventoryCheckAsync(
            int productId,
            int actualQuantity,
            string? checkedBy)
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            var product = await context.Products.FindAsync(productId);

            if (product is null)
            {
                throw new InvalidOperationException($"Product with ID {productId} was not found.");
            }

            var inventoryCheck = new Inventory
            {
                ProductId = productId,
                ExpectedQuantity = product.CurrentStock,
                ActualQuantity = actualQuantity,
                CheckedAt = DateTime.UtcNow,
                CheckedBy = checkedBy
            };

            context.InventoryChecks.Add(inventoryCheck);
            await context.SaveChangesAsync();

            return inventoryCheck;
        }

        /// <summary>
        /// Retrieves all inventory check records from the database, including
        /// the associated product information. Results are ordered by check
        /// date in descending order (most recent first).
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains a list of all <see cref="Inventory"/> entities with their
        /// <see cref="Product"/> navigation properties populated.
        /// </returns>
        public async Task<List<Inventory>> GetAllInventoryChecksAsync()
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            return await context.InventoryChecks
                .Include(check => check.Product)
                .OrderByDescending(check => check.CheckedAt)
                .ToListAsync();
        }

        /// <summary>
        /// Retrieves all inventory check records that have a non-zero
        /// discrepancy between expected and actual quantities. These
        /// records represent potential issues that require investigation.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains a list of <see cref="Inventory"/> entities where the
        /// actual quantity differs from the expected quantity.
        /// </returns>
        public async Task<List<Inventory>> GetChecksWithDiscrepanciesAsync()
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            return await context.InventoryChecks
                .Include(check => check.Product)
                .Where(check => check.ActualQuantity != check.ExpectedQuantity)
                .OrderByDescending(check => check.CheckedAt)
                .ToListAsync();
        }

        /// <summary>
        /// Retrieves all inventory check records for a specific product,
        /// ordered by check date in descending order (most recent first).
        /// </summary>
        /// <param name="productId">
        /// The unique identifier of the product whose inventory checks to retrieve.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains a list of <see cref="Inventory"/> entities for the
        /// specified product.
        /// </returns>
        public async Task<List<Inventory>> GetChecksByProductAsync(int productId)
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            return await context.InventoryChecks
                .Include(check => check.Product)
                .Where(check => check.ProductId == productId)
                .OrderByDescending(check => check.CheckedAt)
                .ToListAsync();
        }

        #endregion
    }
}
