using StudyNotes.Core;

namespace StudyNotes.Tests;

public sealed class NoteTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("notes").FullName;
    public void Dispose() => Directory.Delete(_folder, true);

    private const string Markdown = """
        # Git
        ## 1. What is `rebase`?
        <!-- also: Що таке rebase? | rebase vs merge -->
        Moves commits onto another base.

        ```bash
        # not a topic
        git rebase main
        ```
        ## 2. What is a tag?
        A name for a commit.
        """;

    [Fact]
    public void QuestionsAreReadWithCodeAndOtherWordings()
    {
        var notes = NoteParser.Parse(Markdown);
        Assert.Equal(["What is rebase?", "What is a tag?"], notes.Select(n => n.Question));
        Assert.Equal(["Що таке rebase?", "rebase vs merge"], notes[0].Aliases);
        Assert.Contains("# not a topic", notes[0].Answer);
        Assert.All(notes, n => Assert.Equal("Git", n.Topic));
    }

    [Fact]
    public void LaterFileReplacesTheAnswer()
    {
        File.WriteAllText(Path.Combine(_folder, "a.md"), Markdown);
        File.WriteAllText(Path.Combine(_folder, "b.md"), "# Git\n## What is a tag?\nBetter answer.");
        var notes = NoteParser.ReadFolder(_folder);
        Assert.Equal(2, notes.Count);
        Assert.Equal("Better answer.", notes.Single(n => n.Question == "What is a tag?").Answer);
    }

    [Fact]
    public void StoreKeepsAndReplacesNotes()
    {
        var store = new NoteStore(Path.Combine(_folder, "new"));
        Assert.Empty(store.Load());
        store.Replace(NoteParser.Parse(Markdown));
        Assert.Equal("rebase vs merge", store.Load()[0].Aliases[1]);
        store.Replace([new("SQL", "What is an index?", [], "A sorted structure.")]);
        Assert.Equal("What is an index?", Assert.Single(store.Load()).Question);
    }

    [Fact]
    public void FailedImportLeavesTheOldNotes()
    {
        var store = new NoteStore(_folder);
        store.Replace(NoteParser.Parse(Markdown));
        Note twice = new("SQL", "Same", [], "x");
        Assert.Throws<Microsoft.Data.Sqlite.SqliteException>(() => store.Replace([twice, twice]));
        Assert.Equal(2, store.Load().Count);
    }
}
