using System.Text.RegularExpressions;

namespace StudyNotes.Core;

/// <param name="Aliases">Other wordings of the question, usually in another language.</param>
public sealed record Note(string Topic, string Question, IReadOnlyList<string> Aliases, string Answer);

/// <summary>
/// Reads notes from Markdown. "# " starts a topic and "## " a question; the text below is the answer.
/// A line <c>&lt;!-- also: wording | wording --&gt;</c> under the question adds other wordings.
/// </summary>
public static partial class NoteParser
{
    [GeneratedRegex(@"^\d+\s*[.)]\s*")] private static partial Regex Number();
    [GeneratedRegex(@"^<!--\s*also:\s*(.*?)\s*-->$")] private static partial Regex Also();

    /// <summary>A question that appears again replaces the earlier one, so a later file can improve an answer.</summary>
    public static IReadOnlyList<Note> ReadFolder(string folder)
    {
        var entries = new Dictionary<string, Note>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.EnumerateFiles(folder, "*.md").Order(StringComparer.OrdinalIgnoreCase))
            foreach (var e in Parse(File.ReadAllText(file)))
                entries[e.Question] = entries.TryGetValue(e.Question, out var old) ? Merge(old, e) : e;
        return entries.Values.Where(e => e.Answer.Length > 0).ToList();
    }

    private static Note Merge(Note old, Note next) => new(
        next.Topic.Length > 0 && next.Answer.Length > 0 ? next.Topic : old.Topic, old.Question,
        old.Aliases.Union(next.Aliases, StringComparer.OrdinalIgnoreCase).ToList(), next.Answer.Length > 0 ? next.Answer : old.Answer);

    public static IReadOnlyList<Note> Parse(string markdown)
    {
        var entries = new List<Note>();
        string topic = "", question = "";
        List<string> aliases = [], body = [];
        var fenced = false;
        void Close()
        {
            if (question.Length > 0) entries.Add(new(topic, question, aliases, string.Join("\n", body).Trim().TrimEnd('-').Trim()));
            (question, aliases, body) = ("", [], []);
        }
        foreach (var line in markdown.ReplaceLineEndings("\n").Split('\n'))
        {
            // "# " inside a code block is a shell comment.
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal)) fenced = !fenced;
            else if (!fenced && line.StartsWith("# ", StringComparison.Ordinal)) { Close(); topic = line[2..].Trim(); continue; }
            else if (!fenced && line.StartsWith("## ", StringComparison.Ordinal)) { Close(); question = Number().Replace(line[3..].Trim(), "").Replace("`", ""); continue; }
            else if (!fenced && Also().Match(line.Trim()) is { Success: true } also)
            {
                aliases.AddRange(also.Groups[1].Value.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
                continue;
            }
            body.Add(line);
        }
        Close();
        return entries;
    }
}
