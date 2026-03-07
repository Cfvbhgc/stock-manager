using Microsoft.AspNetCore.Components;
using StockManager.Models;
using StockManager.Services;

namespace StockManager.Pages
{
    /// <summary>
    /// Code-behind class for the Products.razor page component.
    /// Contains all logic for managing the product catalog, including
    /// searching, adding, editing, and deleting products. This class
    /// interacts with the <see cref="ProductService"/> to perform
    /// database operations.
    /// </summary>
    public partial class Products
    {
        #region Injected Services

        /// <summary>
        /// Gets or sets the injected <see cref="ProductService"/> instance
        /// used for all product-related database operations.
        /// </summary>
        [Inject]
        public ProductService ProductServiceInstance { get; set; } = null!;

        #endregion

        #region Page State Properties

        /// <summary>
        /// Gets or sets the complete list of all products loaded from the database.
        /// This list serves as the source data for filtering and display.
        /// </summary>
        private List<Product> AllProducts { get; set; } = new();

        /// <summary>
        /// Gets or sets the filtered list of products currently displayed in the table.
        /// This list is derived from <see cref="AllProducts"/> based on the search term.
        /// </summary>
        private List<Product> FilteredProducts { get; set; } = new();

        /// <summary>
        /// Gets or sets the list of all available product categories,
        /// used to populate the category dropdown in the product form.
        /// </summary>
        private List<Category> Categories { get; set; } = new();

        /// <summary>
        /// Gets or sets the current search term entered by the user.
        /// Used to filter the product list by name or SKU.
        /// </summary>
        private string SearchTerm { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the product entity currently being created or edited
        /// in the modal form dialog.
        /// </summary>
        private Product EditingProduct { get; set; } = new();

        /// <summary>
        /// Gets or sets a value indicating whether the add/edit modal dialog
        /// is currently visible on the page.
        /// </summary>
        private bool IsModalVisible { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the modal is in edit mode
        /// (true) or create mode (false).
        /// </summary>
        private bool IsEditMode { get; set; }

        /// <summary>
        /// Gets or sets the error message displayed in the modal form when
        /// a save operation fails. Empty when there is no error.
        /// </summary>
        private string ErrorMessage { get; set; } = string.Empty;

        #endregion

        #region Lifecycle Methods

        /// <summary>
        /// Called when the component is initialized. Loads all products
        /// and categories from the database.
        /// </summary>
        protected override async Task OnInitializedAsync()
        {
            Categories = await ProductServiceInstance.GetAllCategoriesAsync();
            await LoadProductsAsync();
        }

        #endregion

        #region Data Loading Methods

        /// <summary>
        /// Loads all products from the database and applies the current
        /// search filter to update the displayed product list.
        /// </summary>
        private async Task LoadProductsAsync()
        {
            AllProducts = await ProductServiceInstance.GetAllProductsAsync();
            ApplySearchFilter();
        }

        /// <summary>
        /// Applies the current search term to filter the full product list.
        /// Matches against product name and SKU (case-insensitive).
        /// </summary>
        private void ApplySearchFilter()
        {
            if (string.IsNullOrWhiteSpace(SearchTerm))
            {
                FilteredProducts = AllProducts;
            }
            else
            {
                var normalizedTerm = SearchTerm.Trim().ToLower();
                FilteredProducts = AllProducts
                    .Where(product =>
                        product.Name.ToLower().Contains(normalizedTerm) ||
                        product.SKU.ToLower().Contains(normalizedTerm))
                    .ToList();
            }
        }

        #endregion

        #region Search Handlers

        /// <summary>
        /// Handles the search input change event by re-applying the search
        /// filter to the product list.
        /// </summary>
        private void HandleSearchInputAsync()
        {
            ApplySearchFilter();
        }

        /// <summary>
        /// Clears the search term and resets the displayed product list
        /// to show all products.
        /// </summary>
        private async Task ClearSearchAsync()
        {
            SearchTerm = string.Empty;
            await LoadProductsAsync();
        }

        #endregion

        #region Modal Operations

        /// <summary>
        /// Opens the modal dialog in "Add" mode with a blank product form.
        /// </summary>
        private void OpenAddProductModal()
        {
            EditingProduct = new Product();
            IsEditMode = false;
            IsModalVisible = true;
            ErrorMessage = string.Empty;
        }

        /// <summary>
        /// Opens the modal dialog in "Edit" mode, pre-populated with the
        /// data from the specified product.
        /// </summary>
        /// <param name="product">The product to edit.</param>
        private void OpenEditProductModal(Product product)
        {
            EditingProduct = new Product
            {
                Id = product.Id,
                SKU = product.SKU,
                Name = product.Name,
                Description = product.Description,
                CategoryId = product.CategoryId,
                UnitPrice = product.UnitPrice,
                MinimumStock = product.MinimumStock,
                CurrentStock = product.CurrentStock,
                CreatedAt = product.CreatedAt
            };
            IsEditMode = true;
            IsModalVisible = true;
            ErrorMessage = string.Empty;
        }

        /// <summary>
        /// Closes the modal dialog and resets the form state.
        /// </summary>
        private void CloseModal()
        {
            IsModalVisible = false;
            EditingProduct = new Product();
            ErrorMessage = string.Empty;
        }

        #endregion

        #region CRUD Operations

        /// <summary>
        /// Saves the product currently being edited in the modal form.
        /// Creates a new product or updates an existing one depending
        /// on the current mode (add vs. edit).
        /// </summary>
        private async Task SaveProductAsync()
        {
            try
            {
                ErrorMessage = string.Empty;

                if (IsEditMode)
                {
                    await ProductServiceInstance.UpdateProductAsync(EditingProduct);
                }
                else
                {
                    await ProductServiceInstance.CreateProductAsync(EditingProduct);
                }

                CloseModal();
                await LoadProductsAsync();
            }
            catch (Exception exception)
            {
                ErrorMessage = $"Error saving product: {exception.Message}";
            }
        }

        /// <summary>
        /// Deletes the product with the specified identifier from the database.
        /// After deletion, the product list is reloaded to reflect the change.
        /// </summary>
        /// <param name="productId">
        /// The unique identifier of the product to delete.
        /// </param>
        private async Task DeleteProductAsync(int productId)
        {
            try
            {
                await ProductServiceInstance.DeleteProductAsync(productId);
                await LoadProductsAsync();
            }
            catch (Exception exception)
            {
                ErrorMessage = $"Error deleting product: {exception.Message}";
            }
        }

        #endregion
    }
}
