
using StudyNotes.Core;

namespace StudyNotes.Tests;

public sealed class StudyTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("study").FullName;
    public void Dispose() => Directory.Delete(_folder, true);

    private static StudyCard Card(string question, string answer = "text", string topic = "Git", params string[] aliases) => new(new(topic, question, aliases, answer));

    [Theory]
    [InlineData("Блок 4. LINQ (71–88)", "Що таке LINQ?", "LINQ")]
    [InlineData("Блок 20. Практичні WPF-задачі", "Форма Login", "WPF і MVVM")]
    [InlineData("Блок 14. Git (310–332)", "git push", "Git")]
    [InlineData("Блок 16. AWS (346–361)", "Що таке S3?", "Хмара")]
    [InlineData("Хмара, Kubernetes, безпека, AI", "Як працює RAG?", "AI")]
    [InlineData("Хмара, Kubernetes, безпека, AI", "Як працює Kubernetes?", "Docker і Kubernetes")]
    [InlineData("ASP.NET Core", "Що таке JWT?", "Безпека")]
    [InlineData("React: ситуації та Angular", "Що таке RxJS і Observable?", "Angular")]
    [InlineData("Блок 30. Rust (1–5)", "What is borrowing?", "Rust")]
    [InlineData("", "?", "Інше")]
    public void TopicsBecomeShortCategories(string topic, string question, string category) => Assert.Equal(category, StudyCatalog.CategoryOf(topic, question));

    [Fact]
    public void SearchNeedsEveryWordAndPutsQuestionsFirst()
    {
        StudyCard inAnswer = Card("Кеш", "Redis тримає дані в пам'яті"), inTitle = Card("Як працює Redis?"), alias = Card("Черга", aliases: "Redis streams"), other = Card("Git");
        Assert.Equal([inTitle, alias, inAnswer], StudyCatalog.Search([inAnswer, alias, inTitle, other], " redis "));
        Assert.Equal([inAnswer], StudyCatalog.Search([inAnswer, inTitle, alias, other], "redis памʼяті"));
        Assert.Equal(4, StudyCatalog.Search([inAnswer, inTitle, alias, other], "  ").Count());
    }

    [Fact]
    public void SearchIgnoresMarkdownMarks() => Assert.Single(StudyCatalog.Search([Card("Х", "**Пастка:** `async void` не чекає")], "пастка: async void не"));

    [Fact]
    public void PickSkipsKnownAndTheCurrentQuestion()
    {
        StudyCard known = Card("a"), current = Card("b"), repeat = Card("c"), fresh = Card("d");
        var state = new StudyState { Marks = { ["a"] = StudyMark.Known, ["c"] = StudyMark.Repeat } };
        var random = new Random(1);
        var picked = Enumerable.Range(0, 400).Select(_ => StudyCatalog.Pick([known, current, repeat, fresh], state, current, random)).ToList();
        Assert.DoesNotContain(known, picked);
        Assert.DoesNotContain(current, picked);
        Assert.InRange(picked.Count(c => c == repeat), 260, 340);
    }

    [Fact]
    public void PickWorksWhenEverythingIsKnownOrAlmostNothingIsLeft()
    {
        StudyCard a = Card("a"), b = Card("b");
        var state = new StudyState { Marks = { ["a"] = StudyMark.Known, ["b"] = StudyMark.Known } };
        Assert.Same(b, StudyCatalog.Pick([a, b], state, a, new Random(1)));
        Assert.Same(a, StudyCatalog.Pick([a], state, a, new Random(1)));
        Assert.Null(StudyCatalog.Pick([], state, null, new Random(1)));
    }

    [Fact]
    public void ProgressIsKept()
    {
        var file = new StudyStateFile(_folder);
        file.Save(new StudyState { Marks = { ["Що таке JWT?"] = StudyMark.Known }, Favorites = { "Git" }, LastQuestion = "Git", Zoom = 120, HideAnswers = true });
        var read = new StudyStateFile(_folder).Load();
        Assert.Equal(StudyMark.Known, read.Marks["що таке jwt?"]);
        Assert.Contains("git", read.Favorites);
        Assert.Equal(("Git", 120d, true), (read.LastQuestion, read.Zoom, read.HideAnswers));
    }

    [Theory]
    [InlineData("{ broken")]
    [InlineData("""{ "Marks": { "a": "Nonsense" } }""")]
    public void DamagedProgressIsSetAside(string content)
    {
        File.WriteAllText(Path.Combine(_folder, "study.json"), content);
        Assert.Empty(new StudyStateFile(_folder).Load().Marks);
        Assert.True(File.Exists(Path.Combine(_folder, "study.json.damaged")));
    }
}
