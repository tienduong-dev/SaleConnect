namespace SaleConnect.Core.Utilities;

/// <summary>Đọc số tiền bằng chữ tiếng Việt, ví dụ 1.250.000 → "Một triệu hai trăm năm mươi nghìn đồng".</summary>
public static class MoneyToWords
{
    private static readonly string[] Digits = { "không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín" };
    private static readonly string[] Scales = { "", "nghìn", "triệu", "tỷ", "nghìn tỷ", "triệu tỷ" };

    public static string ToVietnamese(decimal amount)
    {
        var n = (long)Math.Round(Math.Abs(amount), 0);
        if (n == 0) return "Không đồng";

        // Tách thành các nhóm 3 chữ số từ phải sang trái
        var groups = new List<int>();
        while (n > 0) { groups.Add((int)(n % 1000)); n /= 1000; }

        var parts = new List<string>();
        for (var i = groups.Count - 1; i >= 0; i--)
        {
            var g = groups[i];
            if (g == 0) continue;
            // Nhóm không phải nhóm cao nhất thì đọc đủ "không trăm", "linh"
            var full = i < groups.Count - 1;
            parts.Add(ReadGroup(g, full));
            if (Scales[i].Length > 0) parts.Add(Scales[i]);
        }

        var text = string.Join(" ", parts) + " đồng";
        if (amount < 0) text = "âm " + text;
        return char.ToUpper(text[0]) + text[1..];
    }

    private static string ReadGroup(int n, bool full)
    {
        int h = n / 100, t = n / 10 % 10, u = n % 10;
        var words = new List<string>();

        if (h > 0 || full) words.Add($"{Digits[h]} trăm");

        switch (t)
        {
            case 0:
                if (u > 0) words.Add(words.Count > 0 ? $"linh {Digits[u]}" : Digits[u]);
                break;
            case 1:
                words.Add("mười");
                if (u == 5) words.Add("lăm");
                else if (u > 0) words.Add(Digits[u]);
                break;
            default:
                words.Add($"{Digits[t]} mươi");
                if (u == 1) words.Add("mốt");
                else if (u == 4) words.Add("tư");
                else if (u == 5) words.Add("lăm");
                else if (u > 0) words.Add(Digits[u]);
                break;
        }
        return string.Join(" ", words);
    }
}
