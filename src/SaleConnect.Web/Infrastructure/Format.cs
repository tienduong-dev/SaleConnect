using System.Globalization;

namespace SaleConnect.Web.Infrastructure;

public static class Format
{
    private static readonly CultureInfo Vi = new("vi-VN");

    public static string Vnd(decimal value) => value.ToString("#,##0", Vi) + " ₫";

    /// <summary>Rút gọn số tiền lớn: 180.000.000 → "180 tr", 1.200.000.000 → "1,2 tỷ".</summary>
    public static string VndShort(decimal value) => value switch
    {
        >= 1_000_000_000 => (value / 1_000_000_000m).ToString("0.#", Vi) + " tỷ",
        >= 1_000_000 => (value / 1_000_000m).ToString("0.#", Vi) + " tr",
        _ => Vnd(value)
    };

    public static string Date(DateTime? d) => d?.ToString("dd/MM/yyyy") ?? "—";
    public static string DateTime(DateTime? d) => d?.ToString("dd/MM/yyyy HH:mm") ?? "—";
}
