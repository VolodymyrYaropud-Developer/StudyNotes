using System.Text.Json;
using System.Text.Json.Serialization;

namespace StudyNotes.Core;

/// <summary><c>study.json</c> next to the notes. A separate file: the notes database is replaced on every import.</summary>
public sealed class StudyStateFile(string folder)
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping, Converters = { new JsonStringEnumConverter() } };
    private readonly string _path = Path.Combine(folder, "study.json");

    public StudyState Load()
    {
        if (!File.Exists(_path)) return new();
        try
        {
            var read = JsonSerializer.Deserialize<StudyState>(File.ReadAllText(_path), Json) ?? new();
            // The serializer creates its own collections, which compare letter case.
            return read with { Marks = new(read.Marks ?? [], StringComparer.OrdinalIgnoreCase), Favorites = new(read.Favorites ?? [], StringComparer.OrdinalIgnoreCase) };
        }
        catch (JsonException)
        {
            // Kept beside the new file, so the user can still repair it by hand.
            File.Move(_path, _path + ".damaged", overwrite: true);
            return new();
        }
    }

    public void Save(StudyState state)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        // Through a second file, so a crash in the middle cannot leave half of the progress.
        File.WriteAllText(_path + ".tmp", JsonSerializer.Serialize(state, Json));
        File.Move(_path + ".tmp", _path, overwrite: true);
    }
}
