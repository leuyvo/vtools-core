using System.IO;
using System.Text.Json;
using VToolsV4.Core.Constants;
using VToolsV4.RebarShopDrawing.Ports;

namespace VToolsV4.RebarShopDrawing.Services;

public sealed class RebarShopDrawingSettingsStore(string version) : IRebarShopDrawingSettingsStore
{
    private readonly string _folder = Path.Combine(FolderConstants.UserAddinVersionContentFolderPath(version), "RebarShopDrawing");
    public T Load<T>() where T : new()
    {
        string file = Path.Combine(_folder, typeof(T).Name + ".json");
        try { return File.Exists(file) ? JsonSerializer.Deserialize<T>(File.ReadAllText(file)) ?? new T() : new T(); }
        catch (JsonException) { return new T(); }
        catch (IOException) { return new T(); }
    }

    public void Save<T>(T settings)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, typeof(T).Name + ".json"),
            JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
    }
}

