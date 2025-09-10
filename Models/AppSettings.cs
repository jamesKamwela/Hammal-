using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ResearchApp.Models
{
    public class AppSettings
    {
        public bool DarkModeEnabled { get; set; }
        public int DefaultRecordsPerPage { get; set; } = 25;
        public bool NotificationsEnabled { get; set; } = true;
        public bool AnalyticsEnabled { get; set; } = true;


        // Period/Date Settings
        public string DefaultPeriod { get; set; } = "Current Week";
        public bool RememberLastSelectedPeriod { get; set; } = true;
        public DateTime? CustomDateRangeStart { get; set; }
        public DateTime? CustomDateRangeEnd { get; set; }

        // Display Settings
        public string CurrencySymbol { get; set; } = "TL";
        public string CurrencyFormat { get; set; } = "N2"; 
        public bool ShowCurrencySymbolBeforeAmount { get; set; } = true;
        public string DateFormat { get; set; } = "yyyy-MM-dd";
        public bool ShowDayOfWeekInDates { get; set; } = true;
        public int DecimalPlacesForAmounts { get; set; } = 2;
        public int DecimalPlacesForQuantities { get; set; } = 0;

        // Data Loading Settings
        public bool AutoRefreshData { get; set; } = true;
        public int AutoRefreshIntervalMinutes { get; set; } = 5;
        public bool ShowLoadingIndicators { get; set; } = true;
        public bool CacheClientData { get; set; } = true;
        public int CacheExpirationMinutes { get; set; } = 30;

        // Client Statistics Settings
        public string DefaultSortOrder { get; set; } = "TotalEarnings"; // TotalEarnings, JobsCount, ClientName
        public bool SortDescending { get; set; } = true;
        public bool ShowZeroEarningsClients { get; set; } = false;
        public int MaxClientsToDisplay { get; set; } = 100;

        // Navigation Settings
        public bool ShowNavigationBreadcrumbs { get; set; } = true;
        public bool RememberLastViewedClient { get; set; } = true;
        public int LastViewedClientId { get; set; } = 0;

        // Notification Settings
        public bool ShowStatusMessages { get; set; } = true;
        public bool ShowSuccessNotifications { get; set; } = true;
        public bool ShowErrorNotifications { get; set; } = true;
        public int NotificationDurationSeconds { get; set; } = 3;

        // Performance Settings
        public bool EnableDebugLogging { get; set; } = false;
        public bool UseLazyLoading { get; set; } = true;
        public int PageSize { get; set; } = 50;

        // Export Settings
        public string DefaultExportFormat { get; set; } = "CSV"; // CSV, Excel, PDF
        public bool IncludeHeadersInExport { get; set; } = true;
        public string ExportDateFormat { get; set; } = "yyyy-MM-dd";
    }
}
