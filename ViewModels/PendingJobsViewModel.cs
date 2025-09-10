using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.VisualBasic;
using ResearchApp.DataStorage;
using ResearchApp.Helpers;
using ResearchApp.Models;
using ResearchApp.Services;
using ResearchApp.Views;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using Timer = System.Timers.Timer;
using System.Windows.Input;

namespace ResearchApp.ViewModels
{
    public partial class PendingJobsViewModel : ObservableObject
    {
        #region Private Fields and Services
        private readonly IWorkRecordDatabaseService _workRecordDatabaseService;
        private readonly IClientDatabaseService _clientDatabaseService;
        private readonly IEmployeeDatabaseService _employeeDatabaseService;
        private readonly ITabNavigationHelper _tabNavigator;
        private readonly ISettingsService _settingsService;
        private readonly ILogger<PendingJobsViewModel> _logger;

        private Timer _autoRefreshTimer;
        private AppSettings _currentSettings;
        #endregion

        #region Observable Properties
        // Date range properties
        [ObservableProperty] private DateTime _startDate;
        [ObservableProperty] private DateTime _endDate;

        // Summary statistics
        [ObservableProperty] private decimal _totalRevenue;
        [ObservableProperty] private int _totalJobs;

        // UI state properties
        [ObservableProperty] private bool _isLoading;
        [ObservableProperty] private string _statusMessage = string.Empty;

        // Data collections
        [ObservableProperty] private ObservableCollection<WorkRecord> _pendingJobsList = new();
        [ObservableProperty] private ObservableCollection<WorkRecord> _filteredPendingJobsList = new();

        // Settings-related properties
        [ObservableProperty] private bool _showZeroEarningsJobs;
        [ObservableProperty] private int _maxJobsToDisplay = 100;
        [ObservableProperty] private bool _showLoadingIndicators = true;
        [ObservableProperty] private string _currencySymbol = "TL";
        [ObservableProperty] private string _currencyFormat = "N2";
        [ObservableProperty] private bool _showCurrencySymbolBefore = true;
        [ObservableProperty] private int _decimalPlacesForAmounts = 2;
        [ObservableProperty] private string _dateFormat = "yyyy-MM-dd";
        [ObservableProperty] private bool _showDayOfWeekInDates = true;
        [ObservableProperty] private bool _useLazyLoading = true;
        [ObservableProperty] private int _pageSize = 50;
        [ObservableProperty] private string _defaultSortOrder = "TotalEarnings";
        [ObservableProperty] private bool _sortDescending = true;
        [ObservableProperty] private string _selectedPeriod = "Current Week";
        #endregion

        #region Commands and Options
        public ICommand MarkAsCompleteCommand { get; }
        public ICommand MarkAsPaidCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand ExportCommand { get; }

        public List<string> PeriodOptions { get; } = new List<string>{
            "Current Week",
            "Last Week",
            "Last Two Weeks",
            "Last Month",
        };
        #endregion

        #region Constructor and Initialization
        public PendingJobsViewModel(
            ITabNavigationHelper tabNavigator,
            IWorkRecordDatabaseService workRecordDatabaseService,
            IClientDatabaseService clientDatabaseService,
            IEmployeeDatabaseService employeeDatabaseService,
            ISettingsService settingsService,
            ILogger<PendingJobsViewModel> logger)
        {
            // Initialize services
            _workRecordDatabaseService = workRecordDatabaseService;
            _clientDatabaseService = clientDatabaseService;
            _employeeDatabaseService = employeeDatabaseService;
            _tabNavigator = tabNavigator;
            _settingsService = settingsService;
            _logger = logger;

            // Set default date range (current week)
            var today = DateTime.Today;
            StartDate = today.AddDays(-(int)today.DayOfWeek + (int)DayOfWeek.Monday);
            EndDate = StartDate.AddDays(5); // Saturday
            _logger.LogDebug($"Initial date range set: {StartDate} to {EndDate}");

            // Initialize commands
            MarkAsCompleteCommand = new RelayCommand<WorkRecord>(async (record) => await MarkAsComplete(record));
            MarkAsPaidCommand = new RelayCommand<WorkRecord>(async (record) => await MarkAsPaid(record));
            RefreshCommand = new RelayCommand(async () => await LoadPendingJobs());
            ExportCommand = new RelayCommand(async () => await ExportData());

            // Subscribe to messages
            MessagingCenter.Subscribe<SettingsViewModel, AppSettings>(this, "SettingsChanged", OnSettingsChanged);
            MessagingCenter.Subscribe<WorkEntryViewModel>(this, "WorkRecordSaved", async (sender) =>
            {
                _logger.LogDebug("Received WorkRecordSaved message, reloading pending jobs");
                await LoadPendingJobs();
            });

            // Start initialization task
            Task.Run(InitializeAsync);
        }

        private async Task InitializeAsync()
        {
            try
            {
                _logger.LogDebug("Starting database initialization");

                // Load settings first
                await LoadSettings();

                // Initialize all databases in proper order
                await _employeeDatabaseService.InitializeAsync();
                _logger.LogDebug("Employee database initialized");

                await _workRecordDatabaseService.InitializeAsync();
                _logger.LogDebug("WorkRecord database initialized");

                await LoadPendingJobs();
                _logger.LogDebug("Pending jobs loaded");

                // Notify UI of property changes
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    _logger.LogDebug("Notifying UI of property changes");
                    OnPropertyChanged(nameof(PendingJobsList));
                    OnPropertyChanged(nameof(FilteredPendingJobsList));
                });

                // Setup auto-refresh if enabled
                SetupAutoRefresh();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Initialization failed");
            }
        }
        #endregion

        #region Settings Management
        /// <summary>
        /// Loads application settings from storage and applies them to the ViewModel
        /// </summary>
        private async Task LoadSettings()
        {
            try
            {
                _logger.LogDebug("Loading application settings");
                _currentSettings = await _settingsService.GetSettingsAsync();
                ApplySettings(_currentSettings);
                _logger.LogInformation("Settings loaded and applied successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load settings, using defaults");
                _currentSettings = new AppSettings();
                ApplySettings(_currentSettings);
            }
        }

        /// <summary>
        /// Applies settings to ViewModel properties on the main thread
        /// </summary>
        private void ApplySettings(AppSettings settings)
        {
            if (settings == null) return;

            MainThread.BeginInvokeOnMainThread(() =>
            {
                // Period settings
                if (settings.RememberLastSelectedPeriod && !string.IsNullOrEmpty(settings.DefaultPeriod))
                {
                    SelectedPeriod = settings.DefaultPeriod;
                }

                // Currency formatting
                CurrencySymbol = settings.CurrencySymbol ?? "TL";
                CurrencyFormat = settings.CurrencyFormat ?? "N2";
                ShowCurrencySymbolBefore = settings.ShowCurrencySymbolBeforeAmount;
                DecimalPlacesForAmounts = settings.DecimalPlacesForAmounts;

                // Date formatting
                DateFormat = settings.DateFormat ?? "yyyy-MM-dd";
                ShowDayOfWeekInDates = settings.ShowDayOfWeekInDates;

                // Data loading
                ShowLoadingIndicators = settings.ShowLoadingIndicators;
                UseLazyLoading = settings.UseLazyLoading;
                PageSize = settings.PageSize;

                // Sorting
                DefaultSortOrder = settings.DefaultSortOrder ?? "TotalEarnings";
                SortDescending = settings.SortDescending;

                // Display
                ShowZeroEarningsJobs = settings.ShowZeroEarningsClients;
                MaxJobsToDisplay = settings.MaxClientsToDisplay;

                _logger.LogDebug("Settings applied to ViewModel properties");
            });
        }

        /// <summary>
        /// Handles settings change notifications by reapplying settings and refreshing data
        /// </summary>
        private void OnSettingsChanged(SettingsViewModel sender, AppSettings newSettings)
        {
            _logger.LogDebug("Settings changed, applying new settings");
            _currentSettings = newSettings;
            ApplySettings(newSettings);

            // Reapply filters and refresh data
            Task.Run(async () =>
            {
                await LoadPendingJobs();
                SetupAutoRefresh(); // Reset auto-refresh timer if needed
            });
        }

        /// <summary>
        /// Handles period selection changes by updating settings (if enabled) and refreshing data
        /// </summary>
        partial void OnSelectedPeriodChanged(string value)
        {
            _logger.LogDebug($"Period changed to: {value}");

            // Update settings if RememberLastSelectedPeriod is enabled
            if (_currentSettings?.RememberLastSelectedPeriod == true)
            {
                Task.Run(async () =>
                {
                    try
                    {
                        _currentSettings.DefaultPeriod = value;
                        await _settingsService.SaveSettingsAsync(_currentSettings);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to save period selection to settings");
                    }
                });
            }

            Task.Run(LoadPendingJobs);
        }
        #endregion

        #region Data Loading and Processing
        /// <summary>
        /// Main data loading algorithm:
        /// 1. Shows loading indicators if enabled
        /// 2. Retrieves jobs for selected period from database
        /// 3. Applies filters and sorting based on settings
        /// 4. Updates UI collections with pagination if lazy loading is enabled
        /// 5. Calculates and displays summary statistics
        /// 6. Handles errors and shows appropriate notifications
        /// </summary>
        public async Task LoadPendingJobs()
        {
            try
            {
                if (ShowLoadingIndicators)
                {
                    IsLoading = true;
                    if (_currentSettings?.ShowStatusMessages == true)
                    {
                        StatusMessage = "Loading pending jobs...";
                    }
                }

                _logger.LogInformation($"Loading pending jobs for period: {SelectedPeriod}");

                // Ensure database is initialized
                await _workRecordDatabaseService.InitializeAsync();

                // Get jobs for selected period
                var jobs = await _workRecordDatabaseService.GetWorkRecordsByPeriodAsync(SelectedPeriod);
                _logger.LogDebug($"Retrieved {jobs?.Count ?? 0} jobs from database");

                // Apply settings-based filtering and sorting
                var filteredJobs = ApplyFiltersAndSorting(jobs);

                // Update collections on main thread
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    _logger.LogDebug("Updating PendingJobsList");
                    PendingJobsList.Clear();
                    FilteredPendingJobsList.Clear();

                    if (UseLazyLoading && filteredJobs != null && filteredJobs.Count > PageSize)
                    {
                        // Load first page only if lazy loading is enabled
                        var firstPage = filteredJobs.Take(PageSize).ToList();
                        foreach (var job in firstPage)
                        {
                            PendingJobsList.Add(job);
                            FilteredPendingJobsList.Add(job);
                        }
                    }
                    else
                    {
                        foreach (var job in filteredJobs ?? new List<WorkRecord>())
                        {
                            PendingJobsList.Add(job);
                            FilteredPendingJobsList.Add(job);
                        }
                    }

                    CalculateTotals();
                    OnPropertyChanged(nameof(PendingJobsList));
                    OnPropertyChanged(nameof(FilteredPendingJobsList));

                    if (_currentSettings?.ShowStatusMessages == true)
                    {
                        StatusMessage = $"Loaded {FilteredPendingJobsList.Count} jobs successfully";
                        AutoHideStatusMessage();
                    }
                });

                _logger.LogInformation($"Successfully loaded {FilteredPendingJobsList.Count} filtered jobs");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading pending jobs");
                if (_currentSettings?.ShowErrorNotifications == true)
                {
                    await MainThread.InvokeOnMainThreadAsync(() =>
                    {
                        StatusMessage = "Failed to load pending jobs. Please try again.";
                        AutoHideStatusMessage();
                    });
                }
            }
            finally
            {
                await MainThread.InvokeOnMainThreadAsync(() => IsLoading = false);
            }
        }

        /// <summary>
        /// Applies filters and sorting to the jobs collection based on current settings:
        /// 1. Filters out zero-earning jobs if setting is enabled
        /// 2. Sorts by configured property and direction
        /// 3. Applies max display limit
        /// </summary>
        private List<WorkRecord> ApplyFiltersAndSorting(List<WorkRecord> jobs)
        {
            if (jobs == null) return new List<WorkRecord>();

            var filtered = jobs.AsQueryable();

            // Apply zero earnings filter if setting is enabled
            if (!ShowZeroEarningsJobs)
            {
                filtered = filtered.Where(j => j.TotalAmount > 0);
            }

            // Apply sorting based on settings
            filtered = DefaultSortOrder?.ToLower() switch
            {
                "totalearnings" => SortDescending
                    ? filtered.OrderByDescending(j => j.TotalAmount)
                    : filtered.OrderBy(j => j.TotalAmount),
                "jobscount" => SortDescending
                    ? filtered.OrderByDescending(j => j.QuantityCompleted)
                    : filtered.OrderBy(j => j.QuantityCompleted),
                "clientname" => SortDescending
                    ? filtered.OrderByDescending(j => j.ClientName)
                    : filtered.OrderBy(j => j.ClientName),
                "date" => SortDescending
                    ? filtered.OrderByDescending(j => j.WorkDate)
                    : filtered.OrderBy(j => j.WorkDate),
                _ => SortDescending
                    ? filtered.OrderByDescending(j => j.TotalAmount)
                    : filtered.OrderBy(j => j.TotalAmount),
            };

            // Apply max display limit
            var result = filtered.Take(MaxJobsToDisplay).ToList();

            _logger.LogDebug($"Applied filters and sorting: {jobs.Count} -> {result.Count} jobs");
            return result;
        }

        /// <summary>
        /// Calculates and updates summary statistics (total jobs and revenue)
        /// </summary>
        private void CalculateTotals()
        {
            if (FilteredPendingJobsList == null)
            {
                TotalRevenue = 0;
                TotalJobs = 0;
                return;
            }

            TotalRevenue = FilteredPendingJobsList.Sum(j => j.TotalAmount);
            TotalJobs = FilteredPendingJobsList.Count;

            _logger.LogDebug($"Calculated totals: {TotalJobs} jobs, {TotalRevenue:C} revenue");
        }
        #endregion

        #region Auto-Refresh Management
        /// <summary>
        /// Configures auto-refresh timer based on settings:
        /// 1. Disposes existing timer if any
        /// 2. Creates new timer if auto-refresh is enabled
        /// 3. Sets interval from settings
        /// 4. Starts timer with LoadPendingJobs as callback
        /// </summary>
        private void SetupAutoRefresh()
        {
            try
            {
                // Dispose existing timer
                _autoRefreshTimer?.Dispose();

                if (_currentSettings?.AutoRefreshData == true)
                {
                    var intervalMs = _currentSettings.AutoRefreshIntervalMinutes * 60 * 1000;
                    _autoRefreshTimer = new Timer(intervalMs);
                    _autoRefreshTimer.Elapsed += async (sender, e) =>
                    {
                        _logger.LogDebug("Auto-refresh timer triggered");
                        await LoadPendingJobs();
                    };
                    _autoRefreshTimer.Start();

                    _logger.LogInformation($"Auto-refresh enabled with {_currentSettings.AutoRefreshIntervalMinutes} minute interval");
                }
                else
                {
                    _logger.LogDebug("Auto-refresh disabled");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting up auto-refresh");
            }
        }
        #endregion

        #region Job Status Management
        /// <summary>
        /// Marks a job as complete by:
        /// 1. Setting completion flag and date
        /// 2. Resetting payment processed flag
        /// 3. Updating database
        /// 4. Refreshing UI and notifying other components
        /// </summary>
        public async Task MarkAsComplete(WorkRecord record)
        {
            try
            {
                _logger.LogDebug($"Marking job ID {record.Id} as complete");

                record.IsJobCompleted = true;
                record.CompletedDate = DateTime.UtcNow;
                record.IsPaymentProcessed = false;

                _logger.LogDebug("Updating record in database");
                await _workRecordDatabaseService.UpdateWorkRecord(record);

                _logger.LogDebug("Reloading pending jobs");
                await LoadPendingJobs();

                _logger.LogDebug("Sending WorkRecordSaved message");
                MessagingCenter.Send(this, "WorkRecordSaved", record);

                _logger.LogInformation($"Successfully marked job ID {record.Id} as complete");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error marking job {record.Id} as complete");
            }
        }

        /// <summary>
        /// Marks a job as paid by:
        /// 1. Setting paid flag and date
        /// 2. Ensuring job is marked as completed if being paid
        /// 3. Updating database
        /// 4. Refreshing UI
        /// </summary>
        public async Task MarkAsPaid(WorkRecord record)
        {
            try
            {
                _logger.LogDebug($"Marking job ID {record.Id} as paid");

                record.IsPaid = true;
                record.PaidDate = DateTime.UtcNow;

                // Ensure job is marked as completed if being paid
                if (!record.IsJobCompleted)
                {
                    record.IsJobCompleted = true;
                    record.CompletedDate = DateTime.UtcNow;
                }

                _logger.LogDebug("Updating record in database");
                await _workRecordDatabaseService.UpdateWorkRecord(record);

                _logger.LogDebug("Reloading pending jobs");
                await LoadPendingJobs();

                _logger.LogInformation($"Successfully marked job ID {record.Id} as paid");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error marking job {record.Id} as paid");
            }
        }

        /// <summary>
        /// Handles completion toggle from UI with proper error handling and UI updates
        /// </summary>
        public async Task OnCompleteToggledAsync(WorkRecord job, bool isCompleted)
        {
            if (job == null)
            {
                _logger.LogWarning("Attempted to toggle completion for null job");
                return;
            }

            try
            {
                _logger.LogDebug($"Toggling completion for job ID {job.Id} to {isCompleted}");

                // Update the job's completion status
                job.IsJobCompleted = isCompleted;

                if (isCompleted)
                {
                    job.CompletedDate = DateTime.UtcNow;
                    job.IsPaymentProcessed = false; // Reset payment processing status
                }
                else
                {
                    job.CompletedDate = null;
                    job.IsPaymentProcessed = false;
                    job.IsPaid = false; // If uncompleted, also unpaid
                    job.PaidDate = null;
                }

                // Update in database
                await _workRecordDatabaseService.UpdateWorkRecord(job);

                // Recalculate totals
                CalculateTotals();

                // Send notification
                MessagingCenter.Send(this, "WorkRecordSaved", job);

                _logger.LogInformation($"Successfully toggled completion for job ID {job.Id} to {isCompleted}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error toggling completion for job {job.Id}");

                // Revert the UI change if database update failed
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    job.IsJobCompleted = !isCompleted;
                    OnPropertyChanged(nameof(PendingJobsList));
                });

                await Shell.Current.DisplayAlert("Error", "Failed to update job completion status. Please try again.", "OK");
            }
        }

        /// <summary>
        /// Handles payment toggle from UI with proper error handling and UI updates
        /// </summary>
        public async Task OnPaidToggledAsync(WorkRecord job, bool isPaid)
        {
            if (job == null)
            {
                _logger.LogWarning("Attempted to toggle payment for null job");
                return;
            }

            try
            {
                _logger.LogDebug($"Toggling payment for job ID {job.Id} to {isPaid}");

                // Update the job's payment status
                job.IsPaid = isPaid;

                if (isPaid)
                {
                    job.PaidDate = DateTime.UtcNow;
                    // Ensure the job is also marked as completed if being paid
                    if (!job.IsJobCompleted)
                    {
                        job.IsJobCompleted = true;
                        job.CompletedDate = DateTime.UtcNow;
                    }
                }
                else
                {
                    job.PaidDate = null;
                }

                // Update in database
                await _workRecordDatabaseService.UpdateWorkRecord(job);

                // Recalculate totals
                CalculateTotals();

                // Send notification
                MessagingCenter.Send(this, "WorkRecordSaved", job);

                _logger.LogInformation($"Successfully toggled payment for job ID {job.Id} to {isPaid}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error toggling payment for job {job.Id}");

                // Revert the UI change if database update failed
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    job.IsPaid = !isPaid;
                    OnPropertyChanged(nameof(PendingJobsList));
                });

                await Shell.Current.DisplayAlert("Error", "Failed to update job payment status. Please try again.", "OK");
            }
        }
        #endregion

        #region Job Management
        /// <summary>
        /// Deletes a job after confirmation:
        /// 1. Shows confirmation dialog
        /// 2. Deletes from database if confirmed
        /// 3. Updates UI collections
        /// 4. Notifies other components
        /// </summary>
        [RelayCommand]
        private async Task DeleteJobAsync(WorkRecord job)
        {
            if (job == null)
            {
                _logger.LogWarning("Attempted to delete null job");
                return;
            }

            try
            {
                _logger.LogDebug("Attempting to delete job: {JobId} - {JobName}", job.Id, job.JobName);

                // Show confirmation dialog
                bool confirmed = await Shell.Current.DisplayAlert(
                    "Confirm Delete",
                    $"Are you sure you want to delete the job '{job.JobName}' for client '{job.ClientName}'?\n\nThis action cannot be undone.",
                    "Delete",
                    "Cancel");

                if (!confirmed)
                {
                    _logger.LogDebug("Job deletion cancelled by user");
                    return;
                }

                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    IsLoading = true;
                    StatusMessage = "Deleting job...";
                });

                // Delete from database
                bool deleteSuccess = await _workRecordDatabaseService.DeleteWorkRecordByIdAsync(job.Id);

                if (deleteSuccess)
                {
                    await MainThread.InvokeOnMainThreadAsync(() =>
                    {
                        // Remove from UI collection
                        PendingJobsList.Remove(job);

                        // Recalculate totals
                        CalculateTotals();

                        StatusMessage = $"Job '{job.JobName}' deleted successfully";
                    });

                    // Notify other ViewModels about the deletion
                    MessagingCenter.Send<PendingJobsViewModel, WorkRecord>(this, "WorkRecordDeleted", job);

                    _logger.LogInformation("Successfully deleted job: {JobId} - {JobName}", job.Id, job.JobName);

                    // Show success message
                    await Shell.Current.DisplayAlert("Success", $"Job '{job.JobName}' has been deleted.", "OK");
                }
                else
                {
                    _logger.LogError("Failed to delete job from database: {JobId}", job.Id);
                    await MainThread.InvokeOnMainThreadAsync(() =>
                    {
                        StatusMessage = "Failed to delete job";
                    });

                    await Shell.Current.DisplayAlert("Error", "Failed to delete the job. Please try again.", "OK");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting job: {JobId}", job?.Id);

                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    StatusMessage = "Error deleting job";
                });

                await Shell.Current.DisplayAlert("Error", "An error occurred while deleting the job.", "OK");
            }
            finally
            {
                await MainThread.InvokeOnMainThreadAsync(() => IsLoading = false);
            }
        }

        /// <summary>
        /// Updates a work record in database with current timestamp
        /// </summary>
        public async Task UpdateWorkRecord(WorkRecord record)
        {
            try
            {
                _logger.LogDebug($"Updating work record ID: {record.Id}");

                // Set the updated timestamp
                record.UpdatedAt = DateTime.UtcNow;
                _logger.LogDebug($"Set updated timestamp to: {record.UpdatedAt}");

                // Save to database
                _logger.LogDebug("Saving record to database");
                await _workRecordDatabaseService.UpdateWorkRecord(record);

                // Notify other parts of the app
                _logger.LogDebug("Sending WorkRecordUpdated message");
                MessagingCenter.Send(this, "WorkRecordUpdated", record);

                _logger.LogInformation($"Successfully updated work record ID: {record.Id}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating work record ID: {record.Id}");
                throw;
            }
        }
        #endregion

        #region Formatting Utilities
        /// <summary>
        /// Formats currency amount according to settings:
        /// 1. Uses specified decimal places
        /// 2. Places currency symbol before/after as configured
        /// 3. Handles culture-specific formatting
        /// </summary>
        public string FormatCurrency(decimal amount)
        {
            try
            {
                var culture = CultureInfo.CurrentCulture;
                var formatted = amount.ToString(CurrencyFormat, culture);

                if (ShowCurrencySymbolBefore)
                {
                    return $"{CurrencySymbol} {formatted}";
                }
                else
                {
                    return $"{formatted} {CurrencySymbol}";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error formatting currency");
                return amount.ToString("N2");
            }
        }

        /// <summary>
        /// Formats date according to settings:
        /// 1. Uses specified date format
        /// 2. Optionally appends day of week
        /// </summary>
        public string FormatDate(DateTime date)
        {
            try
            {
                var formatted = date.ToString(DateFormat);

                if (ShowDayOfWeekInDates)
                {
                    var dayOfWeek = date.ToString("dddd");
                    return $"{formatted} ({dayOfWeek})";
                }

                return formatted;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error formatting date");
                return date.ToString("yyyy-MM-dd");
            }
        }
        #endregion

        #region Export Functionality
        /// <summary>
        /// Handles data export process:
        /// 1. Checks for available data
        /// 2. Shows progress indicators
        /// 3. Performs export (implementation would depend on export service)
        /// 4. Shows success/error notifications
        /// </summary>
        private async Task ExportData()
        {
            try
            {
                _logger.LogInformation("Starting data export");

                if (FilteredPendingJobsList == null || FilteredPendingJobsList.Count == 0)
                {
                    StatusMessage = "No data to export";
                    return;
                }

                IsLoading = true;
                StatusMessage = "Exporting data...";

                // Implementation would depend on your export service
                // This is a placeholder for the export functionality

                if (_currentSettings?.ShowSuccessNotifications == true)
                {
                    StatusMessage = $"Exported {FilteredPendingJobsList.Count} jobs successfully";
                    AutoHideStatusMessage();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting data");

                if (_currentSettings?.ShowErrorNotifications == true)
                {
                    StatusMessage = "Failed to export data";
                    AutoHideStatusMessage();
                }
            }
            finally
            {
                IsLoading = false;
            }
        }
        #endregion

        #region Helper Methods
        /// <summary>
        /// Automatically hides status message after configured duration
        /// </summary>
        private void AutoHideStatusMessage()
        {
            if (_currentSettings?.NotificationDurationSeconds > 0)
            {
                _ = Task.Delay(_currentSettings.NotificationDurationSeconds * 1000)
                    .ContinueWith(_ => MainThread.BeginInvokeOnMainThread(() => StatusMessage = string.Empty));
            }
        }
        #endregion

        #region Cleanup
        /// <summary>
        /// Cleans up resources:
        /// 1. Disposes auto-refresh timer
        /// 2. Unsubscribes from messaging events
        /// </summary>
        public void Dispose()
        {
            try
            {
                _autoRefreshTimer?.Dispose();

                // Unsubscribe from messaging events
                MessagingCenter.Unsubscribe<WorkEntryViewModel>(this, "WorkRecordSaved");
                MessagingCenter.Unsubscribe<SettingsViewModel, AppSettings>(this, "SettingsChanged");

                _logger.LogDebug("PendingJobsViewModel disposed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disposing PendingJobsViewModel");
            }
        }
        #endregion
    }
}