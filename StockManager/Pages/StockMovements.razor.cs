using Microsoft.AspNetCore.Components;
using StockManager.Models;
using StockManager.Services;

namespace StockManager.Pages
{
    /// <summary>
    /// Code-behind class for the StockMovements.razor page component.
    /// Contains all logic for recording new stock movements (intake and
    /// dispatch) and displaying a filterable history of past movements.
    /// Interacts with both <see cref="StockMovementService"/> and
    /// <see cref="ProductService"/> for data operations.
    /// </summary>
    public partial class StockMovements
    {
        #region Injected Services

        /// <summary>
        /// Gets or sets the injected <see cref="StockMovementService"/> instance
        /// used for recording and querying stock movements.
        /// </summary>
        [Inject]
        public StockMovementService StockMovementServiceInstance { get; set; } = null!;

        /// <summary>
        /// Gets or sets the injected <see cref="ProductService"/> instance
        /// used for loading the product dropdown list.
        /// </summary>
        [Inject]
        public ProductService ProductServiceInstance { get; set; } = null!;

        #endregion

        #region Form Input Properties

        /// <summary>
        /// Gets or sets the ID of the product selected for the new movement.
        /// </summary>
        private int SelectedProductId { get; set; }

        /// <summary>
        /// Gets or sets the type of movement being recorded (Intake or Dispatch).
        /// </summary>
        private StockMovementType SelectedMovementType { get; set; } = StockMovementType.Intake;

        /// <summary>
        /// Gets or sets the quantity entered for the new movement.
        /// </summary>
        private int MovementQuantity { get; set; } = 1;

        /// <summary>
        /// Gets or sets the optional reference string for the new movement.
        /// </summary>
        private string? MovementReference { get; set; }

        /// <summary>
        /// Gets or sets the optional notes for the new movement.
        /// </summary>
        private string? MovementNotes { get; set; }

        /// <summary>
        /// Gets or sets the name of the person recording the movement.
        /// </summary>
        private string? MovementCreatedBy { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a recording operation is in progress.
        /// </summary>
        private bool IsRecording { get; set; }

        #endregion

        #region Filter Properties

        /// <summary>
        /// Gets or sets the product ID used to filter the movement history.
        /// A value of 0 means no product filter is applied.
        /// </summary>
        private int FilterProductId { get; set; }

        /// <summary>
        /// Gets or sets the start date for filtering movements by date range.
        /// </summary>
        private DateTime? FilterStartDate { get; set; }

        /// <summary>
        /// Gets or sets the end date for filtering movements by date range.
        /// </summary>
        private DateTime? FilterEndDate { get; set; }

        #endregion

        #region Data Properties

        /// <summary>
        /// Gets or sets the list of all products available for selection.
        /// </summary>
        private List<Product> AvailableProducts { get; set; } = new();

        /// <summary>
        /// Gets or sets the list of stock movements currently displayed in the table.
        /// </summary>
        private List<StockMovement> DisplayedMovements { get; set; } = new();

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
        /// Called when the component is initialized. Loads products and
        /// recent movements from the database.
        /// </summary>
        protected override async Task OnInitializedAsync()
        {
            AvailableProducts = await ProductServiceInstance.GetAllProductsAsync();
            DisplayedMovements = await StockMovementServiceInstance.GetRecentMovementsAsync(50);
        }

        #endregion

        #region Movement Recording

        /// <summary>
        /// Records a new stock movement based on the form input values.
        /// Validates the input, calls the appropriate service method
        /// (intake or dispatch), and refreshes the movement list.
        /// </summary>
        private async Task RecordMovementAsync()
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

                if (MovementQuantity <= 0)
                {
                    ErrorMessage = "Quantity must be greater than zero.";
                    return;
                }

                IsRecording = true;

                if (SelectedMovementType == StockMovementType.Intake)
                {
                    await StockMovementServiceInstance.RecordIntakeAsync(
                        SelectedProductId,
                        MovementQuantity,
                        MovementReference,
                        MovementNotes,
                        MovementCreatedBy);

                    SuccessMessage = $"Intake of {MovementQuantity} units recorded successfully.";
                }
                else
                {
                    await StockMovementServiceInstance.RecordDispatchAsync(
                        SelectedProductId,
                        MovementQuantity,
                        MovementReference,
                        MovementNotes,
                        MovementCreatedBy);

                    SuccessMessage = $"Dispatch of {MovementQuantity} units recorded successfully.";
                }

                ResetForm();
                AvailableProducts = await ProductServiceInstance.GetAllProductsAsync();
                await ApplyFiltersAsync();
            }
            catch (Exception exception)
            {
                ErrorMessage = exception.Message;
            }
            finally
            {
                IsRecording = false;
            }
        }

        /// <summary>
        /// Resets the movement recording form to its default values.
        /// </summary>
        private void ResetForm()
        {
            SelectedProductId = 0;
            SelectedMovementType = StockMovementType.Intake;
            MovementQuantity = 1;
            MovementReference = null;
            MovementNotes = null;
            MovementCreatedBy = null;
        }

        #endregion

        #region Filter Operations

        /// <summary>
        /// Applies the current filter settings (product and date range)
        /// to reload the movement history table.
        /// </summary>
        private async Task ApplyFiltersAsync()
        {
            if (FilterProductId > 0)
            {
                DisplayedMovements = await StockMovementServiceInstance
                    .GetMovementsByProductAsync(FilterProductId);
            }
            else if (FilterStartDate.HasValue && FilterEndDate.HasValue)
            {
                DisplayedMovements = await StockMovementServiceInstance
                    .GetMovementsByDateRangeAsync(
                        FilterStartDate.Value,
                        FilterEndDate.Value.AddDays(1));
            }
            else
            {
                DisplayedMovements = await StockMovementServiceInstance
                    .GetRecentMovementsAsync(50);
            }
        }

        /// <summary>
        /// Clears all filter settings and reloads the full movement list.
        /// </summary>
        private async Task ClearFiltersAsync()
        {
            FilterProductId = 0;
            FilterStartDate = null;
            FilterEndDate = null;
            await ApplyFiltersAsync();
        }

        #endregion

        #region UI Helpers

        /// <summary>
        /// Returns the appropriate Bootstrap CSS badge class for the given
        /// stock movement type.
        /// </summary>
        /// <param name="movementType">The type of stock movement.</param>
        /// <returns>A CSS class string for the badge element.</returns>
        private static string GetMovementBadgeClass(StockMovementType movementType)
        {
            return movementType switch
            {
                StockMovementType.Intake => "badge-intake",
                StockMovementType.Dispatch => "badge-dispatch",
                StockMovementType.Adjustment => "badge-adjustment",
                _ => "bg-secondary"
            };
        }

        #endregion
    }
}
