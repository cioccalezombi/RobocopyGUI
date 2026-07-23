using System.Text.Json;

namespace RobocopyGUI;

public class HistoryData
{
    public List<string> Origenes { get; set; } = new();
    public List<string> Destinos { get; set; } = new();
}

public static class HistoryManager
{
    private const int MaxItems = 12;

    private static readonly string FolderPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "RobocopyGUI");

    private static readonly string FilePath = Path.Combine(FolderPath, "history.json");

    public static HistoryData Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                var data = JsonSerializer.Deserialize<HistoryData>(json);
                if (data != null) return data;
            }
        }
        catch
        {
            // Si el archivo está corrupto, arrancamos con historial vacío
        }
        return new HistoryData();
    }

    public static void Save(HistoryData data)
    {
        try
        {
            Directory.CreateDirectory(FolderPath);
            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(FilePath, json);
        }
        catch
        {
            // No es crítico si falla el guardado del historial
        }
    }

    public static void AddToList(List<string> list, string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;

        list.RemoveAll(x => string.Equals(x, value, StringComparison.OrdinalIgnoreCase));
        list.Insert(0, value);

        while (list.Count > MaxItems)
            list.RemoveAt(list.Count - 1);
    }
}
