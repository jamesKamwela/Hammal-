// ViewModels/SettingsViewModel.cs
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using ResearchApp.Models;
using ResearchApp.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ResearchApp.ViewModels
{
    public partial class SettingsViewModel : ObservableObject
    {
        private readonly ISettingsService _settingsService;
        private readonly ILogger<SettingsViewModel> _logger;

        public SettingsViewModel(ISettingsService settingsService, ILogger<SettingsViewModel> logger)
        {
            _settingsService = settingsService;
            _logger = logger;

            // Initialize options
            InitializeOptions();

            // Load settings
            LoadSettingsCommand.ExecuteAsync(null);
        }

        // Period/Date Settings
        [ObservableProperty] private string _defaultPeriod = "Current Week";
        [ObservableProperty] private bool _rememberLastSelectedPeriod = true;
        [ObservableProperty] private DateTime? _customDateRangeStart;
        [ObservableProperty] private DateTime? _customDateRangeEnd;

        // Display Settings
        [ObservableProperty] private string _selectedCurrencySymbol = "₺"; // Default to Turkish Lira
        [ObservableProperty] private string _selectedCurrencyFormat = "N2";
        [ObservableProperty] private bool _showCurrencySymbolBeforeAmount = true;
        [ObservableProperty] private string _selectedDateFormat = "yyyy-MM-dd";
        [ObservableProperty] private bool _showDayOfWeekInDates = true;
        [ObservableProperty] private int _decimalPlacesForAmounts = 2;
        [ObservableProperty] private int _decimalPlacesForQuantities = 0;

        // Data Loading Settings
        [ObservableProperty] private bool _autoRefreshData = true;
        [ObservableProperty] private int _autoRefreshIntervalMinutes = 5;
        [ObservableProperty] private bool _showLoadingIndicators = true;
        [ObservableProperty] private bool _cacheClientData = true;
        [ObservableProperty] private int _cacheExpirationMinutes = 30;

        // Client Statistics Settings
        [ObservableProperty] private string _defaultSortOrder = "TotalEarnings";
        [ObservableProperty] private bool _sortDescending = true;
        [ObservableProperty] private bool _showZeroEarningsClients = false;
        [ObservableProperty] private int _maxClientsToDisplay = 100;

        // Navigation Settings
        [ObservableProperty] private bool _showNavigationBreadcrumbs = true;
        [ObservableProperty] private bool _rememberLastViewedClient = true;

        // Notification Settings
        [ObservableProperty] private bool _showStatusMessages = true;
        [ObservableProperty] private bool _showSuccessNotifications = true;
        [ObservableProperty] private bool _showErrorNotifications = true;
        [ObservableProperty] private int _notificationDurationSeconds = 3;

        // Performance Settings
        [ObservableProperty] private bool _enableDebugLogging = false;
        [ObservableProperty] private bool _useLazyLoading = true;
        [ObservableProperty] private int _pageSize = 50;

        // Export Settings
        [ObservableProperty] private string _defaultExportFormat = "CSV";
        [ObservableProperty] private bool _includeHeadersInExport = true;
        [ObservableProperty] private string _exportDateFormat = "yyyy-MM-dd";

        // UI State
        [ObservableProperty] private bool _isLoading = false;
        [ObservableProperty] private bool _hasUnsavedChanges = false;
        [ObservableProperty] private string _statusMessage = string.Empty;

        // Options for dropdowns
        public List<string> PeriodOptions { get; private set; }
        public List<string> CurrencyFormatOptions { get; private set; }
        public List<string> CurrencySymbols { get; private set; }
        public List<string> DateFormatOptions { get; private set; }
        public List<string> SortOrderOptions { get; private set; }
        public List<string> ExportFormatOptions { get; private set; }
        public List<int> RefreshIntervalOptions { get; private set; }
        public List<int> NotificationDurationOptions { get; private set; }
        public List<int> PageSizeOptions { get; private set; }

        private void InitializeOptions()
        {
            PeriodOptions = new List<string>
            {
                "Current Week",
                "Last Week",
                "Last Two Weeks",
                "Last Month",
            };

            CurrencySymbols = new List<string>
            {
                "₺", // Turkish Lira
                "€",  // Euro
                "$"   // Dollar
            };

            CurrencyFormatOptions = new List<string>
            {
                "N0",
                "N1",
                "N2",
                "N3",
                "C0",
                "C1",
                "C2"
            };

            DateFormatOptions = new List<string>
            {
                "yyyy-MM-dd",
                "dd/MM/yyyy",
                "MM/dd/yyyy",
                "dd-MM-yyyy",
                "yyyy/MM/dd",
                "dd MMM yyyy",
                "MMM dd, yyyy"
            };

            SortOrderOptions = new List<string>
            {
                "TotalEarnings",
                "JobsCount",
                "ClientName"
            };

            ExportFormatOptions = new List<string>
            {
                "CSV",
                "Excel",
                "PDF"
            };

            RefreshIntervalOptions = new List<int> { 1, 2, 5, 10, 15, 30, 60 };
            NotificationDurationOptions = new List<int> { 1, 2, 3, 5, 10 };
            PageSizeOptions = new List<int> { 10, 25, 50, 100, 200, 500 };
        }

        [RelayCommand]
        private async Task LoadSettingsAsync()
        {
            try
            {
                IsLoading = true;
                StatusMessage = "Loading settings...";

                var settings = await _settingsService.GetSettingsAsync();

                // Map settings to properties
                DefaultPeriod = settings.DefaultPeriod;
                RememberLastSelectedPeriod = settings.RememberLastSelectedPeriod;
                CustomDateRangeStart = settings.CustomDateRangeStart;
                CustomDateRangeEnd = settings.CustomDateRangeEnd;

                SelectedCurrencySymbol = settings.CurrencySymbol;
                SelectedCurrencyFormat = settings.CurrencyFormat;
                ShowCurrencySymbolBeforeAmount = settings.ShowCurrencySymbolBeforeAmount;
                SelectedDateFormat = settings.DateFormat;
                ShowDayOfWeekInDates = settings.ShowDayOfWeekInDates;
                DecimalPlacesForAmounts = settings.DecimalPlacesForAmounts;
                DecimalPlacesForQuantities = settings.DecimalPlacesForQuantities;

                AutoRefreshData = settings.AutoRefreshData;
                AutoRefreshIntervalMinutes = settings.AutoRefreshIntervalMinutes;
                ShowLoadingIndicators = settings.ShowLoadingIndicators;
                CacheClientData = settings.CacheClientData;
                CacheExpirationMinutes = settings.CacheExpirationMinutes;

                DefaultSortOrder = settings.DefaultSortOrder;
                SortDescending = settings.SortDescending;
                ShowZeroEarningsClients = settings.ShowZeroEarningsClients;
                MaxClientsToDisplay = settings.MaxClientsToDisplay;

                ShowNavigationBreadcrumbs = settings.ShowNavigationBreadcrumbs;
                RememberLastViewedClient = settings.RememberLastViewedClient;

                ShowStatusMessages = settings.ShowStatusMessages;
                ShowSuccessNotifications = settings.ShowSuccessNotifications;
                ShowErrorNotifications = settings.ShowErrorNotifications;
                NotificationDurationSeconds = settings.NotificationDurationSeconds;

                EnableDebugLogging = settings.EnableDebugLogging;
                UseLazyLoading = settings.UseLazyLoading;
                PageSize = settings.PageSize;

                DefaultExportFormat = settings.DefaultExportFormat;
                IncludeHeadersInExport = settings.IncludeHeadersInExport;
                ExportDateFormat = settings.ExportDateFormat;

                HasUnsavedChanges = false;
                StatusMessage = "Settings loaded successfully";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading settings");
                StatusMessage = "Failed to load settings";
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private async Task SaveSettingsAsync()
        {
            try
            {
                IsLoading = true;
                StatusMessage = "Saving settings...";

                var settings = new AppSettings
                {
                    DefaultPeriod = DefaultPeriod,
                    RememberLastSelectedPeriod = RememberLastSelectedPeriod,
                    CustomDateRangeStart = CustomDateRangeStart,
                    CustomDateRangeEnd = CustomDateRangeEnd,

                    CurrencySymbol = SelectedCurrencySymbol,
                    CurrencyFormat = SelectedCurrencyFormat,
                    ShowCurrencySymbolBeforeAmount = ShowCurrencySymbolBeforeAmount,
                    DateFormat = SelectedDateFormat,
                    ShowDayOfWeekInDates = ShowDayOfWeekInDates,
                    DecimalPlacesForAmounts = DecimalPlacesForAmounts,
                    DecimalPlacesForQuantities = DecimalPlacesForQuantities,

                    AutoRefreshData = AutoRefreshData,
                    AutoRefreshIntervalMinutes = AutoRefreshIntervalMinutes,
                    ShowLoadingIndicators = ShowLoadingIndicators,
                    CacheClientData = CacheClientData,
                    CacheExpirationMinutes = CacheExpirationMinutes,

                    DefaultSortOrder = DefaultSortOrder,
                    SortDescending = SortDescending,
                    ShowZeroEarningsClients = ShowZeroEarningsClients,
                    MaxClientsToDisplay = MaxClientsToDisplay,

                    ShowNavigationBreadcrumbs = ShowNavigationBreadcrumbs,
                    RememberLastViewedClient = RememberLastViewedClient,

                    ShowStatusMessages = ShowStatusMessages,
                    ShowSuccessNotifications = ShowSuccessNotifications,
                    ShowErrorNotifications = ShowErrorNotifications,
                    NotificationDurationSeconds = NotificationDurationSeconds,

                    EnableDebugLogging = EnableDebugLogging,
                    UseLazyLoading = UseLazyLoading,
                    PageSize = PageSize,

                    DefaultExportFormat = DefaultExportFormat,
                    IncludeHeadersInExport = IncludeHeadersInExport,
                    ExportDateFormat = ExportDateFormat
                };

                await _settingsService.SaveSettingsAsync(settings);

                HasUnsavedChanges = false;
                StatusMessage = "Settings saved successfully";

                // Notify other parts of the app that settings have changed
                MessagingCenter.Send(this, "SettingsChanged", settings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving settings");
                StatusMessage = "Failed to save settings";
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private async Task ResetToDefaultsAsync()
        {
            try
            {
                var result = await Application.Current.MainPage.DisplayAlert(
                    "Reset Settings",
                    "Are you sure you want to reset all settings to their default values?",
                    "Yes",
                    "Cancel");

                if (result)
                {
                    await _settingsService.ResetToDefaultsAsync();
                    await LoadSettingsAsync();
                    StatusMessage = "Settings reset to defaults";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resetting settings");
                StatusMessage = "Failed to reset settings";
            }
        }

        [RelayCommand]
        private async Task TestNotificationAsync()
        {
            StatusMessage = "This is a test notification that will disappear automatically";
            await Task.Delay(NotificationDurationSeconds * 1000);
            StatusMessage = string.Empty;
        }

        // Helper method to format currency amounts based on current settings
        public string FormatCurrencyAmount(decimal amount)
        {
            try
            {
                var format = SelectedCurrencyFormat;
                var symbol = SelectedCurrencySymbol;
                var showSymbolBefore = ShowCurrencySymbolBeforeAmount;
                var decimalPlaces = DecimalPlacesForAmounts;

                // For C formats, we'll handle the symbol manually to respect the positioning setting
                if (format.StartsWith("C"))
                {
                    // Extract the number format part
                    var numberFormat = format.Replace("C", "N");
                    var formattedNumber = amount.ToString(numberFormat);

                    return showSymbolBefore ? $"{symbol}{formattedNumber}" : $"{formattedNumber}{symbol}";
                }
                else
                {
                    // For N formats, just format the number
                    return amount.ToString(format);
                }
            }
            catch
            {
                return amount.ToString();
            }
        }

        // Property change handlers to track unsaved changes
        partial void OnDefaultPeriodChanged(string value) => HasUnsavedChanges = true;
        partial void OnRememberLastSelectedPeriodChanged(bool value) => HasUnsavedChanges = true;
        partial void OnCustomDateRangeStartChanged(DateTime? value) => HasUnsavedChanges = true;
        partial void OnCustomDateRangeEndChanged(DateTime? value) => HasUnsavedChanges = true;
        partial void OnSelectedCurrencySymbolChanged(string value) => HasUnsavedChanges = true;
        partial void OnSelectedCurrencyFormatChanged(string value) => HasUnsavedChanges = true;
        partial void OnShowCurrencySymbolBeforeAmountChanged(bool value) => HasUnsavedChanges = true;
        partial void OnSelectedDateFormatChanged(string value) => HasUnsavedChanges = true;
        partial void OnShowDayOfWeekInDatesChanged(bool value) => HasUnsavedChanges = true;
        partial void OnDecimalPlacesForAmountsChanged(int value) => HasUnsavedChanges = true;
        partial void OnDecimalPlacesForQuantitiesChanged(int value) => HasUnsavedChanges = true;
        partial void OnAutoRefreshDataChanged(bool value) => HasUnsavedChanges = true;
        partial void OnAutoRefreshIntervalMinutesChanged(int value) => HasUnsavedChanges = true;
        partial void OnShowLoadingIndicatorsChanged(bool value) => HasUnsavedChanges = true;
        partial void OnCacheClientDataChanged(bool value) => HasUnsavedChanges = true;
        partial void OnCacheExpirationMinutesChanged(int value) => HasUnsavedChanges = true;
        partial void OnDefaultSortOrderChanged(string value) => HasUnsavedChanges = true;
        partial void OnSortDescendingChanged(bool value) => HasUnsavedChanges = true;
        partial void OnShowZeroEarningsClientsChanged(bool value) => HasUnsavedChanges = true;
        partial void OnMaxClientsToDisplayChanged(int value) => HasUnsavedChanges = true;
        partial void OnShowNavigationBreadcrumbsChanged(bool value) => HasUnsavedChanges = true;
        partial void OnRememberLastViewedClientChanged(bool value) => HasUnsavedChanges = true;
        partial void OnShowStatusMessagesChanged(bool value) => HasUnsavedChanges = true;
        partial void OnShowSuccessNotificationsChanged(bool value) => HasUnsavedChanges = true;
        partial void OnShowErrorNotificationsChanged(bool value) => HasUnsavedChanges = true;
        partial void OnNotificationDurationSecondsChanged(int value) => HasUnsavedChanges = true;
        partial void OnEnableDebugLoggingChanged(bool value) => HasUnsavedChanges = true;
        partial void OnUseLazyLoadingChanged(bool value) => HasUnsavedChanges = true;
        partial void OnPageSizeChanged(int value) => HasUnsavedChanges = true;
        partial void OnDefaultExportFormatChanged(string value) => HasUnsavedChanges = true;
        partial void OnIncludeHeadersInExportChanged(bool value) => HasUnsavedChanges = true;
        partial void OnExportDateFormatChanged(string value) => HasUnsavedChanges = true;
    }
}