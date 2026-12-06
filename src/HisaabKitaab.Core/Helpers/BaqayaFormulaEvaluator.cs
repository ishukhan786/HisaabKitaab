using System.Data;
using System.Globalization;

namespace HisaabKitaab.Core.Helpers;

/// <summary>
/// Evaluates the configurable Hisaab Register Baqaya formula using decimal precision.
/// Supported variables:
///   Dirham       - AED amount
///   Pkr          - PKR amount
///   ExchangeRate - Default or per-session AED-to-PKR exchange rate
/// Supported operators: +, -, *, /, parentheses ( )
/// Example formulas:
///   "(Dirham * ExchangeRate) - Pkr"  (default: remaining PKR owed/due)
///   "Pkr - (Dirham * ExchangeRate)"
///   "Dirham - (Pkr / ExchangeRate)"
/// </summary>
public static class BaqayaFormulaEvaluator
{
    public const string DefaultFormula = "(Dirham * ExchangeRate) - Pkr";

    public static decimal Evaluate(string? formula, decimal dirham, decimal pkr, decimal exchangeRate)
    {
        var expr = string.IsNullOrWhiteSpace(formula) ? DefaultFormula : formula.Trim();

        try
        {
            var substituted = expr
                .Replace("ExchangeRate", exchangeRate.ToString(CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase)
                .Replace("Dirham", dirham.ToString(CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase)
                .Replace("Pkr", pkr.ToString(CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase);

            // Guard against division by zero
            using var dt = new DataTable();
            var raw = dt.Compute(substituted, string.Empty);
            if (raw is null || raw == DBNull.Value)
                return Math.Round((dirham * exchangeRate) - pkr, 2);

            var result = Convert.ToDecimal(raw, CultureInfo.InvariantCulture);
            return Math.Round(result, 2, MidpointRounding.AwayFromZero);
        }
        catch
        {
            return Math.Round((dirham * exchangeRate) - pkr, 2, MidpointRounding.AwayFromZero);
        }
    }

    public static bool TryValidate(string? formula, out string? error)
    {
        if (string.IsNullOrWhiteSpace(formula))
        {
            error = "فارمولا خالی نہیں ہو سکتا۔";
            return false;
        }

        try
        {
            _ = Evaluate(formula, 100m, 5000m, 75m);
            error = null;
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }
}
