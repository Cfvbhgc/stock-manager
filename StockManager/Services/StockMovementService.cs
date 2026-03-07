using Microsoft.EntityFrameworkCore;
using StockManager.Data;
using StockManager.Models;

namespace StockManager.Services
{
    /// <summary>
    /// Provides business logic operations for managing stock movements
    /// within the warehouse inventory system. This service handles the
    /// recording of product intake, dispatch, and adjustment operations,
    /// automatically updating the associated product's current stock level.
    /// It also supports querying movement history by product and date range.
    /// </summary>
    public class StockMovementService
    {
        #region Private Fields

        /// <summary>
        /// The factory used to create scoped instances of the database context.
        /// </summary>
        private readonly IDbContextFactory<StockDbContext> _contextFactory;

        #endregion

        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="StockMovementService"/> class
        /// with the specified database context factory.
        /// </summary>
        /// <param name="contextFactory">
        /// The factory used to create instances of <see cref="StockDbContext"/>
        /// for database operations.
        /// </param>
        public StockMovementService(IDbContextFactory<StockDbContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        #endregion

        #region Record Movement Operations

        /// <summary>
        /// Records a new stock intake movement for the specified product.
        /// This operation adds the specified quantity to the product's
        /// current stock level and creates a corresponding movement record
        /// in the database for audit purposes.
        /// </summary>
        /// <param name="productId">
        /// The unique identifier of the product receiving the intake.
        /// </param>
        /// <param name="quantity">
        /// The number of units being received. Must be a positive integer.
        /// </param>
        /// <param name="reference">
        /// An optional reference number (e.g., purchase order number) for
        /// this intake operation.
        /// </param>
        /// <param name="notes">
        /// Optional notes or comments about this intake operation.
        /// </param>
        /// <param name="createdBy">
        /// The name or identifier of the user recording this intake.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains the created <see cref="StockMovement"/> entity.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Thrown when the quantity is less than or equal to zero.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the specified product does not exist.
        /// </exception>
        public async Task<StockMovement> RecordIntakeAsync(
            int productId,
            int quantity,
            string? reference,
            string? notes,
            string? createdBy)
        {
            if (quantity <= 0)
            {
                throw new ArgumentException("Intake quantity must be a positive number.", nameof(quantity));
            }

            using var context = await _contextFactory.CreateDbContextAsync();
            var product = await context.Products.FindAsync(productId);

            if (product is null)
            {
                throw new InvalidOperationException($"Product with ID {productId} was not found.");
            }

            product.CurrentStock += quantity;

            var stockMovement = new StockMovement
            {
                ProductId = productId,
                Quantity = quantity,
                Type = StockMovementType.Intake,
                Reference = reference,
                Notes = notes,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = createdBy
            };

            context.StockMovements.Add(stockMovement);
            await context.SaveChangesAsync();

            return stockMovement;
        }

        /// <summary>
        /// Records a new stock dispatch movement for the specified product.
        /// This operation subtracts the specified quantity from the product's
        /// current stock level and creates a corresponding movement record
        /// in the database for audit purposes. The quantity is stored as a
        /// negative value in the movement record.
        /// </summary>
        /// <param name="productId">
        /// The unique identifier of the product being dispatched.
        /// </param>
        /// <param name="quantity">
        /// The number of units being dispatched. Must be a positive integer
        /// and cannot exceed the product's current stock level.
        /// </param>
        /// <param name="reference">
        /// An optional reference number (e.g., shipping order number) for
        /// this dispatch operation.
        /// </param>
        /// <param name="notes">
        /// Optional notes or comments about this dispatch operation.
        /// </param>
        /// <param name="createdBy">
        /// The name or identifier of the user recording this dispatch.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains the created <see cref="StockMovement"/> entity.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Thrown when the quantity is less than or equal to zero.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the specified product does not exist or when the
        /// dispatch quantity exceeds the current stock level.
        /// </exception>
        public async Task<StockMovement> RecordDispatchAsync(
            int productId,
            int quantity,
            string? reference,
            string? notes,
            string? createdBy)
        {
            if (quantity <= 0)
            {
                throw new ArgumentException("Dispatch quantity must be a positive number.", nameof(quantity));
            }

            using var context = await _contextFactory.CreateDbContextAsync();
            var product = await context.Products.FindAsync(productId);

            if (product is null)
            {
                throw new InvalidOperationException($"Product with ID {productId} was not found.");
            }

            if (product.CurrentStock < quantity)
            {
                throw new InvalidOperationException(
                    $"Insufficient stock. Current stock: {product.CurrentStock}, requested: {quantity}.");
            }

            product.CurrentStock -= quantity;

            var stockMovement = new StockMovement
            {
                ProductId = productId,
                Quantity = -quantity,
                Type = StockMovementType.Dispatch,
                Reference = reference,
                Notes = notes,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = createdBy
            };

            context.StockMovements.Add(stockMovement);
            await context.SaveChangesAsync();

            return stockMovement;
        }

        #endregion

        #region Query Operations

        /// <summary>
        /// Retrieves the most recent stock movements from the database,
        /// including the associated product information. Results are ordered
        /// by creation date in descending order (most recent first).
        /// </summary>
        /// <param name="numberOfMovements">
        /// The maximum number of recent movements to retrieve. Defaults to 50.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains a list of the most recent <see cref="StockMovement"/> entities.
        /// </returns>
        public async Task<List<StockMovement>> GetRecentMovementsAsync(int numberOfMovements = 50)
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            return await context.StockMovements
                .Include(movement => movement.Product)
                .OrderByDescending(movement => movement.CreatedAt)
                .Take(numberOfMovements)
                .ToListAsync();
        }

        /// <summary>
        /// Retrieves all stock movements for a specific product, ordered
        /// by creation date in descending order (most recent first).
        /// </summary>
        /// <param name="productId">
        /// The unique identifier of the product whose movements to retrieve.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains a list of <see cref="StockMovement"/> entities for the
        /// specified product.
        /// </returns>
        public async Task<List<StockMovement>> GetMovementsByProductAsync(int productId)
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            return await context.StockMovements
                .Include(movement => movement.Product)
                .Where(movement => movement.ProductId == productId)
                .OrderByDescending(movement => movement.CreatedAt)
                .ToListAsync();
        }

        /// <summary>
        /// Retrieves all stock movements that occurred within the specified
        /// date range, ordered by creation date in descending order.
        /// </summary>
        /// <param name="startDate">
        /// The start of the date range (inclusive).
        /// </param>
        /// <param name="endDate">
        /// The end of the date range (inclusive).
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains a list of <see cref="StockMovement"/> entities within
        /// the specified date range.
        /// </returns>
        public async Task<List<StockMovement>> GetMovementsByDateRangeAsync(
            DateTime startDate,
            DateTime endDate)
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            return await context.StockMovements
                .Include(movement => movement.Product)
                .Where(movement =>
                    movement.CreatedAt >= startDate &&
                    movement.CreatedAt <= endDate)
                .OrderByDescending(movement => movement.CreatedAt)
                .ToListAsync();
        }

        /// <summary>
        /// Returns the total count of stock movements recorded in the system.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains the total number of stock movement records.
        /// </returns>
        public async Task<int> GetTotalMovementCountAsync()
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            return await context.StockMovements.CountAsync();
        }

        #endregion
    }
}
