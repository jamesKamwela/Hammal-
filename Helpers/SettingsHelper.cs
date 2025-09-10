using ResearchApp.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ResearchApp.Helpers
{
    public static class SettingsHelper
    {
        public static string FormatCurrency(decimal amount, AppSettings settings)
        {
            var formattedAmount = amount.ToString(settings.CurrencyFormat);
            return settings.ShowCurrencySymbolBeforeAmount
                ? $"{settings.CurrencySymbol}\u00A0{formattedAmount}"
                : $"{formattedAmount}\u00A0{settings.CurrencySymbol}";
        }

        public static string FormatDate(DateTime date, AppSettings settings)
        {
            var formattedDate = date.ToString(settings.DateFormat);
            return settings.ShowDayOfWeekInDates
                ? $"{formattedDate} ({date:ddd})"
                : formattedDate;
        }

        public static string FormatQuantity(decimal quantity, string unit, AppSettings settings)
        {
            var format = settings.DecimalPlacesForQuantities == 0 ? "N0" : $"N{settings.DecimalPlacesForQuantities}";
            return $"{quantity.ToString(format)} {unit}";
        }
    }
}
