using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ResearchApp.Models
{
    public interface ISettingsService
    {
        Task<AppSettings> GetSettingsAsync();
        Task SaveSettingsAsync(AppSettings settings);
        Task ResetToDefaultsAsync();
        Task<T> GetSettingAsync<T>(string key, T defaultValue = default);
        Task SetSettingAsync<T>(string key, T value);

        // Convenience methods for common settings
        Task<string> GetDefaultPeriodAsync();
        Task SetDefaultPeriodAsync(string period);
        Task<string> GetCurrencyFormatAsync();
        Task<string> GetDateFormatAsync();
    }
}
