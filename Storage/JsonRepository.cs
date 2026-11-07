using System.Text.Encodings.Web;
using System.Text.Json;

namespace Library.Storage;

// Сховище даних бібліотеки у форматі JSON
public class JsonRepository : IRepository
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _jsonOptions;

    public JsonRepository(string filePath = "library_data.json")
    {
        _filePath = filePath;
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
    }

    public LibraryData Load()
    {
        if (!File.Exists(_filePath))
        {
            return new LibraryData();
        }

        try
        {
            string json = File.ReadAllText(_filePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new LibraryData();
            }

            LibraryData? data = JsonSerializer.Deserialize<LibraryData>(json, _jsonOptions);
            if (data == null)
            {
                return new LibraryData();
            }

            // На випадок якщо якісь списки в JSON були null
            data.Books ??= new();
            data.Readers ??= new();
            data.Loans ??= new();
            return data;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Помилка читання файлу {_filePath}: {ex.Message}");
            Console.WriteLine("Буде використано порожню базу даних.");
            return new LibraryData();
        }
    }

    public void Save(LibraryData data)
    {
        try
        {
            string? directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(data, _jsonOptions);
            File.WriteAllText(_filePath, json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Не вдалося зберегти дані у файл {_filePath}: {ex.Message}");
        }
    }
}
