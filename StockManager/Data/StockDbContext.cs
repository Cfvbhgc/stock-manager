using Microsoft.EntityFrameworkCore;
using StockManager.Models;

namespace StockManager.Data
{
    /// <summary>
    /// Represents the Entity Framework Core database context for the
    /// StockManager warehouse inventory management system. This context
    /// manages the connection to the SQLite database and provides access
    /// to all entity sets (tables) used throughout the application.
    /// It also handles model configuration, relationship mapping, and
    /// initial data seeding for categories and sample products.
    /// </summary>
    public class StockDbContext : DbContext
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="StockDbContext"/> class
        /// with the specified database context options, including the connection
        /// string and database provider configuration.
        /// </summary>
        /// <param name="options">
        /// The options to be used by the <see cref="DbContext"/>, typically
        /// configured in <c>Program.cs</c> to use the SQLite provider.
        /// </param>
        public StockDbContext(DbContextOptions<StockDbContext> options)
            : base(options)
        {
        }

        #endregion

        #region DbSet Properties

        /// <summary>
        /// Gets or sets the <see cref="DbSet{TEntity}"/> of <see cref="Product"/>
        /// entities. This property provides access to the Products table in the
        /// database and supports querying, inserting, updating, and deleting
        /// product records.
        /// </summary>
        public DbSet<Product> Products { get; set; } = null!;

        /// <summary>
        /// Gets or sets the <see cref="DbSet{TEntity}"/> of <see cref="Category"/>
        /// entities. This property provides access to the Categories table in the
        /// database and supports querying, inserting, updating, and deleting
        /// category records.
        /// </summary>
        public DbSet<Category> Categories { get; set; } = null!;

        /// <summary>
        /// Gets or sets the <see cref="DbSet{TEntity}"/> of <see cref="StockMovement"/>
        /// entities. This property provides access to the StockMovements table in the
        /// database and supports querying, inserting, updating, and deleting
        /// stock movement records.
        /// </summary>
        public DbSet<StockMovement> StockMovements { get; set; } = null!;

        /// <summary>
        /// Gets or sets the <see cref="DbSet{TEntity}"/> of <see cref="Inventory"/>
        /// entities. This property provides access to the InventoryChecks table in the
        /// database and supports querying, inserting, updating, and deleting
        /// inventory check records.
        /// </summary>
        public DbSet<Inventory> InventoryChecks { get; set; } = null!;

        #endregion

        #region Model Configuration

        /// <summary>
        /// Configures the entity models, relationships, constraints, and indexes
        /// for the StockManager database schema. This method is called by Entity
        /// Framework Core during model creation and is used to apply Fluent API
        /// configurations that cannot be expressed through data annotations alone.
        /// Also seeds the database with initial category and product data.
        /// </summary>
        /// <param name="modelBuilder">
        /// The builder used to construct the model for this context. Provides
        /// methods for configuring entities, relationships, and seed data.
        /// </param>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            #region Product Configuration

            modelBuilder.Entity<Product>(entity =>
            {
                entity.HasIndex(p => p.SKU)
                    .IsUnique()
                    .HasDatabaseName("IX_Products_SKU");

                entity.HasIndex(p => p.Name)
                    .HasDatabaseName("IX_Products_Name");

                entity.HasOne(p => p.Category)
                    .WithMany(c => c.Products)
                    .HasForeignKey(p => p.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            #endregion

            #region StockMovement Configuration

            modelBuilder.Entity<StockMovement>(entity =>
            {
                entity.HasIndex(sm => sm.CreatedAt)
                    .HasDatabaseName("IX_StockMovements_CreatedAt");

                entity.HasOne(sm => sm.Product)
                    .WithMany()
                    .HasForeignKey(sm => sm.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            #endregion

            #region Inventory Configuration

            modelBuilder.Entity<Inventory>(entity =>
            {
                entity.HasIndex(i => i.CheckedAt)
                    .HasDatabaseName("IX_InventoryChecks_CheckedAt");

                entity.HasOne(i => i.Product)
                    .WithMany()
                    .HasForeignKey(i => i.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            #endregion

            #region Seed Data

            modelBuilder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Electronics" },
                new Category { Id = 2, Name = "Office Supplies" },
                new Category { Id = 3, Name = "Furniture" },
                new Category { Id = 4, Name = "Raw Materials" },
                new Category { Id = 5, Name = "Packaging" }
            );

            modelBuilder.Entity<Product>().HasData(
                new Product
                {
                    Id = 1,
                    SKU = "ELEC-001",
                    Name = "Wireless Mouse",
                    Description = "Ergonomic wireless mouse with USB receiver",
                    CategoryId = 1,
                    UnitPrice = 24.99m,
                    MinimumStock = 50,
                    CurrentStock = 120,
                    CreatedAt = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc)
                },
                new Product
                {
                    Id = 2,
                    SKU = "ELEC-002",
                    Name = "USB-C Hub",
                    Description = "7-in-1 USB-C hub with HDMI, USB 3.0, and SD card reader",
                    CategoryId = 1,
                    UnitPrice = 49.99m,
                    MinimumStock = 30,
                    CurrentStock = 45,
                    CreatedAt = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc)
                },
                new Product
                {
                    Id = 3,
                    SKU = "OFFC-001",
                    Name = "A4 Copy Paper (500 sheets)",
                    Description = "Standard white A4 copy paper, 80gsm",
                    CategoryId = 2,
                    UnitPrice = 5.99m,
                    MinimumStock = 200,
                    CurrentStock = 350,
                    CreatedAt = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc)
                },
                new Product
                {
                    Id = 4,
                    SKU = "OFFC-002",
                    Name = "Ballpoint Pens (Box of 12)",
                    Description = "Medium point blue ink ballpoint pens",
                    CategoryId = 2,
                    UnitPrice = 3.49m,
                    MinimumStock = 100,
                    CurrentStock = 80,
                    CreatedAt = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc)
                },
                new Product
                {
                    Id = 5,
                    SKU = "FURN-001",
                    Name = "Adjustable Standing Desk",
                    Description = "Electric height-adjustable standing desk, 160x80cm",
                    CategoryId = 3,
                    UnitPrice = 399.99m,
                    MinimumStock = 10,
                    CurrentStock = 8,
                    CreatedAt = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc)
                },
                new Product
                {
                    Id = 6,
                    SKU = "RAWM-001",
                    Name = "Steel Sheet (1m x 2m)",
                    Description = "Cold-rolled steel sheet, 2mm thickness",
                    CategoryId = 4,
                    UnitPrice = 89.00m,
                    MinimumStock = 25,
                    CurrentStock = 15,
                    CreatedAt = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc)
                },
                new Product
                {
                    Id = 7,
                    SKU = "PACK-001",
                    Name = "Cardboard Box (Medium)",
                    Description = "Single-wall corrugated cardboard box, 40x30x30cm",
                    CategoryId = 5,
                    UnitPrice = 1.25m,
                    MinimumStock = 500,
                    CurrentStock = 620,
                    CreatedAt = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc)
                },
                new Product
                {
                    Id = 8,
                    SKU = "PACK-002",
                    Name = "Bubble Wrap Roll (50m)",
                    Description = "Standard bubble wrap roll, 50m x 1.2m",
                    CategoryId = 5,
                    UnitPrice = 18.50m,
                    MinimumStock = 40,
                    CurrentStock = 22,
                    CreatedAt = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc)
                }
            );

            #endregion
        }

        #endregion
    }
}
