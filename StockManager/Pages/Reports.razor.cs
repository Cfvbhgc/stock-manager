using Microsoft.AspNetCore.Components;
using StockManager.Models;
using StockManager.Services;

namespace StockManager.Pages
{
    /// <summary>
    /// Code-behind class for the Reports.razor page component.
    /// Contains all logic for generating and displaying warehouse
    /// inventory reports including stock balance, movement history,
    /// and low stock alerts. This class interacts with the
    /// <see cref="ReportService"/> to retrieve report data.
    /// </summary>
    public partial class Reports
    {
        #region Injected Services

        /// <summary>
        /// Gets or sets the injected <see cref="ReportService"/> instance
        /// used for generating all report types.
        /// </summary>
        [Inject]
        public ReportService ReportServiceInstance { get; set; } = null!;

        #endregion

        #region Tab State

        /// <summary>
        /// Gets or sets the identifier of the currently active report tab.
        /// Valid values are "balance", "movements", and "lowstock".
        /// </summary>
        private string ActiveTab { get; set; } = "balance";

        #endregion

        #region Report Data Properties

        /// <summary>
        /// Gets or sets the list of stock balance report items, containing
        /// current stock levels and inventory valuations for all products.
        /// </summary>
        private List<StockBalanceReportItem> BalanceReportItems { get; set; } = new();

        /// <summary>
        /// Gets or sets the list of movement report items, containing
        /// stock movement details within the selected date range.
        /// </summary>
        private List<MovementReportItem> MovementReportItems { get; set; } = new();

        /// <summary>
        /// Gets or sets the list of low stock alert report items, containing
        /// products that are at or below their minimum stock threshold.
        /// </summary>
        private List<LowStockAlertReportItem> LowStockReportItems { get; set; } = new();

        #endregion

        #region Movement Report Filters

        /// <summary>
        /// Gets or sets the start date for the movement history report filter.
        /// Defaults to 30 days before the current date.
        /// </summary>
        private DateTime MovementReportStartDate { get; set; } = DateTime.UtcNow.AddDays(-30);

        /// <summary>
        /// Gets or sets the end date for the movement history report filter.
        /// Defaults to the current date.
        /// </summary>
        private DateTime MovementReportEndDate { get; set; } = DateTime.UtcNow;

        #endregion

        #region Lifecycle Methods

        /// <summary>
        /// Called when the component is initialized. Loads the default
        /// report data (stock balance) for display.
        /// </summary>
        protected override async Task OnInitializedAsync()
        {
            await LoadBalanceReportAsync();
            await LoadLowStockReportAsync();
        }

        #endregion

        #region Tab Navigation

        /// <summary>
        /// Switches the active report tab to the specified tab identifier
        /// and loads the corresponding report data if not already loaded.
        /// </summary>
        /// <param name="tabIdentifier">
        /// The identifier of the tab to activate. Valid values are
        /// "balance", "movements", and "lowstock".
        /// </param>
        private async Task SwitchTabAsync(string tabIdentifier)
        {
            ActiveTab = tabIdentifier;

            switch (tabIdentifier)
            {
                case "balance":
                    await LoadBalanceReportAsync();
                    break;
                case "movements":
                    await LoadMovementReportAsync();
                    break;
                case "lowstock":
                    await LoadLowStockReportAsync();
                    break;
            }
        }

        #endregion

        #region Report Loading Methods

        /// <summary>
        /// Loads the stock balance report data from the report service.
        /// This report shows all products with their current stock levels,
        /// unit prices, and total inventory values.
        /// </summary>
        private async Task LoadBalanceReportAsync()
        {
            BalanceReportItems = await ReportServiceInstance.GetStockBalanceReportAsync();
        }

        /// <summary>
        /// Loads the movement history report data from the report service
        /// for the currently selected date range.
        /// </summary>
        private async Task LoadMovementReportAsync()
        {
            MovementReportItems = await ReportServiceInstance.GetMovementReportAsync(
                MovementReportStartDate,
                MovementReportEndDate.AddDays(1));
        }

        /// <summary>
        /// Loads the low stock alert report data from the report service.
        /// This report shows all products that are at or below their
        /// minimum stock threshold.
        /// </summary>
        private async Task LoadLowStockReportAsync()
        {
            LowStockReportItems = await ReportServiceInstance.GetLowStockAlertReportAsync();
        }

        #endregion

        #region UI Helpers

        /// <summary>
        /// Returns the appropriate Bootstrap CSS badge class for the given
        /// stock movement type, used for visual differentiation in report tables.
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
