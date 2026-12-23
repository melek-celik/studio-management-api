using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace StudioManagement.Services;

public static class InputRules
{
    // Kişi adı: yalnızca harf; kelimeler boşluk, kesme işareti, nokta veya tire ile ayrılabilir. Rakam yok.
    private static readonly Regex PersonPattern = new(@"^\p{L}+(?:[ '’.\-]+\p{L}+)*$", RegexOptions.CultureInvariant);
    // Salon / ders türü adı: harf ve rakam serbest ("Salon 1"), ama en az bir harf olmalı.
    private static readonly Regex LabelPattern = new(@"^(?=.*\p{L})[\p{L}\d]+(?:[ '’.&/\-]+[\p{L}\d]+)*$", RegexOptions.CultureInvariant);

    public static decimal Money(decimal? value, string field)
    {
        if (value is null || value < 0 || value > 1000000 || decimal.Round(value.Value, 2) != value)
            throw new ValidationException($"{field} 0-1000000 arasında, en fazla iki ondalık basamaklı olmalıdır.");
        return value.Value;
    }

    public static string PersonName(string? value, string field)
    {
        var text = value?.Trim() ?? "";
        if (text.Length < 2 || text.Length > 100)
            throw new ValidationException($"{field} boş olamaz; 2-100 karakter olmalıdır.");
        if (!PersonPattern.IsMatch(text))
            throw new ValidationException($"{field} yalnızca harf içermelidir; rakam ve özel karakter kullanılamaz.");
        return text;
    }

    public static string Label(string? value, string field)
    {
        var text = value?.Trim() ?? "";
        if (text.Length < 2 || text.Length > 100)
            throw new ValidationException($"{field} boş olamaz; 2-100 karakter olmalıdır.");
        if (!LabelPattern.IsMatch(text))
            throw new ValidationException($"{field} yalnızca harf, rakam ve boşluk içerebilir; en az bir harf içermelidir.");
        return text;
    }
}
