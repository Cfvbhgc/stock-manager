using Microsoft.AspNetCore.Components;
using StockManager.Models;
using StockManager.Services;

namespace StockManager.Pages
{
    /// <summary>
    /// Code-behind class for the InventoryCheck.razor page component.
    /// Contains all logic for recording physical inventory counts,
    /// comparing them against expected system quantities, and displaying
    /// discrepancies that require investigation. This class interacts
    /// with the <see cref="InventoryService"/> and <see cref="ProductService"/>
    /// for data operations.
    /// </summary>
    public partial class InventoryCheck
    {
        #region Injected Services

        /// <summary>
        /// Gets or sets the injected <see cref="InventoryService"/> instance
        /// used for recording and querying inventory checks.
        /// </summary>
        [Inject]
        public InventoryService InventoryServiceInstance { get; set; } = null!;

        /// <summary>
        /// Gets or sets the injected <see cref="ProductService"/> instance
        /// used for loading the product dropdown list.
        /// </summary>
        [Inject]
        public ProductService ProductServiceInstance { get; set; } = null!;

        #endregion

        #region Form Input Properties

        /// <summary>
        /// Gets or sets the ID of the product selected for the inventory count.
        /// </summary>
        private int SelectedProductId { get; set; }

        /// <summary>
        /// Gets or sets the actual quantity counted during the physical inventory.
        /// </summary>
        private int ActualQuantityInput { get; set; }

        /// <summary>
        /// Gets or sets the name of the person performing the inventory check.
        /// </summary>
        private string? CheckedByInput { get; set; }

        #endregion

        #region Data Properties

        /// <summary>
        /// Gets or sets the list of all products available for selection
        /// in the inventory check form.
        /// </summary>
        private List<Product> AvailableProducts { get; set; } = new();

        /// <summary>
        /// Gets or sets the complete list of all inventory checks, ordered
        /// by date in descending order.
        /// </summary>
        private List<Inventory> AllInventoryChecks { get; set; } = new();

        /// <summary>
        /// Gets or sets the list of inventory checks that have non-zero
        /// discrepancies between expected and actual quantities.
        /// </summary>
        private List<Inventory> DiscrepancyChecks { get; set; } = new();

        /// <summary>
        /// Gets or sets the success message displayed after a successful operation.
        /// </summary>
        private string SuccessMessage { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the error message displayed when an operation fails.
        /// </summary>
        private string ErrorMessage { get; set; } = string.Empty;

        #endregion

        #region Lifecycle Methods

        /// <summary>
        /// Called when the component is initialized. Loads all products,
        /// inventory checks, and discrepancy records from the database.
        /// </summary>
        protected override async Task OnInitializedAsync()
        {
            await LoadDataAsync();
        }

        #endregion

        #region Data Loading

        /// <summary>
        /// Loads all required data from the database, including the product
        /// list, all inventory checks, and checks with discrepancies.
        /// </summary>
        private async Task LoadDataAsync()
        {
            AvailableProducts = await ProductServiceInstance.GetAllProductsAsync();
            AllInventoryChecks = await InventoryServiceInstance.GetAllInventoryChecksAsync();
            DiscrepancyChecks = await InventoryServiceInstance.GetChecksWithDiscrepanciesAsync();
        }

        #endregion

        #region Inventory Check Recording

        /// <summary>
        /// Records a new inventory check based on the form input values.
        /// Validates the input, creates the inventory check record through
        /// the service, and refreshes the displayed data.
        /// </summary>
        private async Task RecordInventoryCheckAsync()
        {
            try
            {
                ErrorMessage = string.Empty;
                SuccessMessage = string.Empty;

                if (SelectedProductId == 0)
                {
                    ErrorMessage = "Please select a product.";
                    return;
                }

                var inventoryCheckResult = await InventoryServiceInstance.CreateInventoryCheckAsync(
                    SelectedProductId,
                    ActualQuantityInput,
                    CheckedByInput);

                var discrepancyValue = inventoryCheckResult.Discrepancy;
                if (discrepancyValue == 0)
                {
                    SuccessMessage = "Inventory check recorded. No discrepancy found — stock matches.";
                }
                else
                {
                    var direction = discrepancyValue > 0 ? "surplus" : "shortage";
                    SuccessMessage = $"Inventory check recorded. Discrepancy: {discrepancyValue} ({direction}).";
                }

                SelectedProductId = 0;
                ActualQuantityInput = 0;
                CheckedByInput = null;

                await LoadDataAsync();
            }
            catch (Exception exception)
            {
                ErrorMessage = exception.Message;
            }
        }

        #endregion
    }
}
