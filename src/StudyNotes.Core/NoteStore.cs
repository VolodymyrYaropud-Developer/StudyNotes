using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace StudyNotes.Core;

/// <summary>Imported questions in <c>notes.db</c>.</summary>
public sealed class NoteStore(string folder)
{
    private readonly string _path = Path.Combine(folder, "notes.db");

    public bool Exists => File.Exists(_path);

    public IReadOnlyList<Note> Load()
    {
        if (!Exists) return [];
        using var connection = Open();
        using var select = connection.CreateCommand();
        select.CommandText = "SELECT topic, question, aliases, answer FROM notes ORDER BY id";
        using var reader = select.ExecuteReader();
        var notes = new List<Note>();
        while (reader.Read())
            notes.Add(new(reader.GetString(0), reader.GetString(1), JsonSerializer.Deserialize<string[]>(reader.GetString(2)) ?? [], reader.GetString(3)));
        return notes;
    }

    /// <summary>In one transaction: a failed import leaves the old notes.</summary>
    public void Replace(IReadOnlyList<Note> notes)
    {
        Directory.CreateDirectory(folder);
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var delete = connection.CreateCommand();
        delete.CommandText = "DELETE FROM notes";
        delete.ExecuteNonQuery();
        using var insert = connection.CreateCommand();
        insert.CommandText = "INSERT INTO notes (topic, question, aliases, answer) VALUES ($topic, $question, $aliases, $answer)";
        foreach (var name in (string[])["$topic", "$question", "$aliases", "$answer"]) insert.Parameters.Add(name, SqliteType.Text);
        foreach (var note in notes)
        {
            insert.Parameters["$topic"].Value = note.Topic;
            insert.Parameters["$question"].Value = note.Question;
            insert.Parameters["$aliases"].Value = JsonSerializer.Serialize(note.Aliases);
            insert.Parameters["$answer"].Value = note.Answer;
            insert.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    private SqliteConnection Open()
    {
        // Without pooling the file is free again as soon as the connection closes.
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = _path, Pooling = false, DefaultTimeout = 3 }.ToString());
        try
        {
            connection.Open();
            using var create = connection.CreateCommand();
            create.CommandText = """
                CREATE TABLE IF NOT EXISTS notes (
                    id INTEGER PRIMARY KEY,
                    topic TEXT NOT NULL,
                    question TEXT NOT NULL UNIQUE,
                    aliases TEXT NOT NULL DEFAULT '[]',
                    answer TEXT NOT NULL);
                """;
            create.ExecuteNonQuery();
            return connection;
        }
        catch { connection.Dispose(); throw; }
    }
}
