using Microsoft.Extensions.Logging;
using Microsoft.Maui.Storage;
using ResearchApp.Models;
using System;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Threading.Tasks;


namespace ResearchApp.Services
{
    public class SettingsService : ISettingsService
    {
        private readonly ILogger<SettingsService> _logger;
        private AppSettings _cachedSettings;
        private readonly string _settingsKey = "app_settings";
        private readonly SemaphoreSlim _loadLock = new (1,1);

        public SettingsService(ILogger<SettingsService> logger)
        {
            _logger = logger;
        }


        public async Task<AppSettings> GetSettingsAsync()
        {
            if (_cachedSettings != null)
                return _cachedSettings;
            await _loadLock.WaitAsync();

            try
            {
                if (_cachedSettings != null)
                    return _cachedSettings;

                var settingsJson = await SecureStorage.GetAsync(_settingsKey);
                _cachedSettings = string.IsNullOrEmpty(settingsJson) ? new AppSettings()
                : JsonSerializer.Deserialize<AppSettings>(settingsJson);

                return _cachedSettings;
               
   
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading settings, using defaults");
                _cachedSettings = new AppSettings();
            }

            return _cachedSettings;
        }
        public async Task SaveSettingsAsync(AppSettings settings)
        {
            try
            {
                var settingsJson = JsonSerializer.Serialize(settings, new JsonSerializerOptions
                {
                    WriteIndented = true
                });
                await SecureStorage.SetAsync(_settingsKey, settingsJson);
                _cachedSettings = settings;
                _logger.LogDebug("Settings saved successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving settings");
                throw;
            }
        }

        /*   public async Task SaveSettingsAsync(AppSettings settings)
    {
        try
        {
            var json = JsonSerializer.Serialize(settings);
            _preferences.Set(SettingsKey, json);
            _logger.LogInformation("Settings saved successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving settings");
        }
    }*/
        public async Task ResetToDefaultsAsync()
        {
            var defaultSettings = new AppSettings();
            await SaveSettingsAsync(defaultSettings);
        }

        public async Task<T> GetSettingAsync<T>(string key, T defaultValue = default)
        {
            var settings = await GetSettingsAsync();
            var property = typeof(AppSettings).GetProperty(key);
            if (property != null)
            {
                var value = property.GetValue(settings);
                if (value is T typedValue)
                    return typedValue;
            }
            return defaultValue;
        }

        public async Task SetSettingAsync<T>(string key, T value)
        {
            var settings = await GetSettingsAsync();
            var property = typeof(AppSettings).GetProperty(key);
            if (property != null && property.CanWrite)
            {
                property.SetValue(settings, value);
                await SaveSettingsAsync(settings);
            }
        }

        // Convenience methods
        public async Task<string> GetDefaultPeriodAsync()
        {
            var settings = await GetSettingsAsync();
            return settings.DefaultPeriod;
        }
        public async Task SetDefaultPeriodAsync(string period)
        {
            var settings = await GetSettingsAsync();
            settings.DefaultPeriod = period;
            await SaveSettingsAsync(settings);
        }

        public async Task<string> GetCurrencyFormatAsync()
        {
            var settings = await GetSettingsAsync();
            return settings.CurrencyFormat;
        }

        public async Task<string> GetDateFormatAsync()
        {
            var settings = await GetSettingsAsync();
            return settings.DateFormat;
        }

    }
}
