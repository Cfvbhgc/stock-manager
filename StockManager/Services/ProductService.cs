using Microsoft.EntityFrameworkCore;
using StockManager.Data;
using StockManager.Models;

namespace StockManager.Services
{
    /// <summary>
    /// Provides business logic operations for managing products within
    /// the warehouse inventory system. This service encapsulates all
    /// CRUD (Create, Read, Update, Delete) operations for products,
    /// as well as specialized queries such as searching by name or SKU
    /// and retrieving products that have fallen below their minimum
    /// stock threshold.
    /// </summary>
    public class ProductService
    {
        #region Private Fields

        /// <summary>
        /// The factory used to create scoped instances of the database context.
        /// Using a factory ensures each operation gets a fresh context, which
        /// is essential for Blazor Server's long-lived circuit connections.
        /// </summary>
        private readonly IDbContextFactory<StockDbContext> _contextFactory;

        #endregion

        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ProductService"/> class
        /// with the specified database context factory.
        /// </summary>
        /// <param name="contextFactory">
        /// The factory used to create instances of <see cref="StockDbContext"/>
        /// for database operations.
        /// </param>
        public ProductService(IDbContextFactory<StockDbContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        #endregion

        #region Read Operations

        /// <summary>
        /// Retrieves all products from the database, including their associated
        /// category information. The products are ordered alphabetically by name.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains a list of all <see cref="Product"/> entities with their
        /// <see cref="Category"/> navigation properties populated.
        /// </returns>
        public async Task<List<Product>> GetAllProductsAsync()
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Products
                .Include(product => product.Category)
                .OrderBy(product => product.Name)
                .ToListAsync();
        }

        /// <summary>
        /// Retrieves a single product by its unique identifier, including
        /// its associated category information.
        /// </summary>
        /// <param name="productId">
        /// The unique identifier of the product to retrieve.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains the <see cref="Product"/> entity if found, or <c>null</c>
        /// if no product exists with the specified identifier.
        /// </returns>
        public async Task<Product?> GetProductByIdAsync(int productId)
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Products
                .Include(product => product.Category)
                .FirstOrDefaultAsync(product => product.Id == productId);
        }

        /// <summary>
        /// Searches for products whose name or SKU contains the specified
        /// search term. The search is case-insensitive and returns results
        /// ordered alphabetically by product name.
        /// </summary>
        /// <param name="searchTerm">
        /// The text to search for within product names and SKU codes.
        /// If null or empty, all products are returned.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains a list of <see cref="Product"/> entities matching the
        /// search criteria.
        /// </returns>
        public async Task<List<Product>> SearchProductsAsync(string? searchTerm)
        {
            using var context = await _contextFactory.CreateDbContextAsync();

            var query = context.Products
                .Include(product => product.Category)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var normalizedSearchTerm = searchTerm.Trim().ToLower();
                query = query.Where(product =>
                    product.Name.ToLower().Contains(normalizedSearchTerm) ||
                    product.SKU.ToLower().Contains(normalizedSearchTerm));
            }

            return await query
                .OrderBy(product => product.Name)
                .ToListAsync();
        }

        /// <summary>
        /// Retrieves all products whose current stock level is at or below
        /// their configured minimum stock threshold. These products require
        /// attention and possible restocking.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains a list of <see cref="Product"/> entities that are at or
        /// below their minimum stock level, ordered by the severity of the
        /// shortage (most critical first).
        /// </returns>
        public async Task<List<Product>> GetLowStockProductsAsync()
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Products
                .Include(product => product.Category)
                .Where(product => product.CurrentStock <= product.MinimumStock)
                .OrderBy(product => product.CurrentStock - product.MinimumStock)
                .ToListAsync();
        }

        /// <summary>
        /// Returns the total number of products in the database.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains the total count of product records.
        /// </returns>
        public async Task<int> GetTotalProductCountAsync()
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Products.CountAsync();
        }

        #endregion

        #region Write Operations

        /// <summary>
        /// Creates a new product record in the database. The product's
        /// <see cref="Product.CreatedAt"/> property is automatically set
        /// to the current UTC date and time.
        /// </summary>
        /// <param name="product">
        /// The <see cref="Product"/> entity to add to the database.
        /// The <see cref="Product.Id"/> property will be populated with the
        /// auto-generated identifier after the operation completes.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains the created <see cref="Product"/> entity with its
        /// auto-generated identifier.
        /// </returns>
        public async Task<Product> CreateProductAsync(Product product)
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            product.CreatedAt = DateTime.UtcNow;
            context.Products.Add(product);
            await context.SaveChangesAsync();
            return product;
        }

        /// <summary>
        /// Updates an existing product record in the database with the
        /// provided property values. All modifiable properties of the
        /// product are overwritten with the new values.
        /// </summary>
        /// <param name="product">
        /// The <see cref="Product"/> entity containing the updated values.
        /// The <see cref="Product.Id"/> must match an existing record.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation.
        /// </returns>
        public async Task UpdateProductAsync(Product product)
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            var existingProduct = await context.Products.FindAsync(product.Id);
            if (existingProduct is not null)
            {
                existingProduct.SKU = product.SKU;
                existingProduct.Name = product.Name;
                existingProduct.Description = product.Description;
                existingProduct.CategoryId = product.CategoryId;
                existingProduct.UnitPrice = product.UnitPrice;
                existingProduct.MinimumStock = product.MinimumStock;
                existingProduct.CurrentStock = product.CurrentStock;
                await context.SaveChangesAsync();
            }
        }

        /// <summary>
        /// Deletes a product record from the database by its unique identifier.
        /// This operation will fail if the product has associated stock movements
        /// or inventory checks due to foreign key constraints.
        /// </summary>
        /// <param name="productId">
        /// The unique identifier of the product to delete.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous operation.
        /// </returns>
        public async Task DeleteProductAsync(int productId)
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            var productToDelete = await context.Products.FindAsync(productId);
            if (productToDelete is not null)
            {
                context.Products.Remove(productToDelete);
                await context.SaveChangesAsync();
            }
        }

        #endregion

        #region Category Operations

        /// <summary>
        /// Retrieves all product categories from the database, ordered
        /// alphabetically by name.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result
        /// contains a list of all <see cref="Category"/> entities.
        /// </returns>
        public async Task<List<Category>> GetAllCategoriesAsync()
        {
            using var context = await _contextFactory.CreateDbContextAsync();
            return await context.Categories
                .OrderBy(category => category.Name)
                .ToListAsync();
        }

        #endregion
    }
}
