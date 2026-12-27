using System.Globalization;
using System.Text.Json;

namespace Trilex.Installer.Core;

// The mod installer and the standalone game installer share only UI language.
// Never infer mod text/voice packages from a Windows preference.
public static class InstallerLanguage
{
    public static string Load(string home, CultureInfo? display = null)
    {
        var path = Path.Combine(home, "preferences.json");
        try
        {
            if (File.Exists(path))
            {
                var saved = Json.Read<Dictionary<string,string>>(path).GetValueOrDefault("ui");
                if (saved is "pl" or "en") return saved;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or JsonException) { }
        return (display ?? CultureInfo.CurrentUICulture).TwoLetterISOLanguageName == "pl" ? "pl" : "en";
    }

    public static void Save(string home, string language)
    {
        if (language is not ("en" or "pl")) throw new ArgumentOutOfRangeException(nameof(language));
        var path = Path.Combine(home, "preferences.json");
        var values = new Dictionary<string,string>();
        try
        {
            if (File.Exists(path)) values = Json.Read<Dictionary<string,string>>(path);
        }
        catch (Exception ex) when (ex is InvalidDataException or JsonException) { }
        values["ui"] = language;
        Json.Write(path, values);
    }
}
