using System.IO;
using System.Text.Json;
using KenticoLogViewer.Models;

namespace KenticoLogViewer.Services;

public interface IAppSettingsStore
{
    AppSettings Load();
    void Save(AppSettings settings);
}

public class AppSettingsStore : IAppSettingsStore
{
    private static readonly string StorePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "KenticoLogViewer",
        "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public AppSettings Load()
    {
        if (!File.Exists(StorePath))
            return new AppSettings();

        try
        {
            var json = File.ReadAllText(StorePath);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        var dir = Path.GetDirectoryName(StorePath)!;
        Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(StorePath, json);
    }
}
