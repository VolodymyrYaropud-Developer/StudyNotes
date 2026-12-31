using System.Text.RegularExpressions;

namespace StudyNotes.Core;

public enum StudyMark { New, Repeat, Known }

/// <summary>What the user has marked. Kept by question title, so importing the notes again does not lose it.</summary>
public sealed record StudyState
{
    public Dictionary<string, StudyMark> Marks { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Favorites { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public string? LastQuestion { get; init; }
    public double Zoom { get; init; } = 100;
    public bool HideAnswers { get; init; }
}

public sealed class StudyCard
{
    private readonly string _question, _wordings, _everything;

    public StudyCard(Note entry)
    {
        Entry = entry;
        Category = StudyCatalog.CategoryOf(entry.Topic, entry.Question);
        _question = StudyCatalog.Fold(entry.Question);
        _wordings = _question + "\n" + StudyCatalog.Fold(string.Join('\n', entry.Aliases));
        _everything = _wordings + "\n" + StudyCatalog.Fold(entry.Answer);
    }

    public Note Entry { get; }
    public string Category { get; }

    /// <returns>0 when a word is missing, 1 when some words are only in the answer, 2 when the other wordings are needed, 3 when the question has them all.</returns>
    internal int Rank(string[] words) => words.All(_question.Contains) ? 3 : words.All(_wordings.Contains) ? 2 : words.All(_everything.Contains) ? 1 : 0;
}

/// <summary>Groups and searches the notes for reading. The source files have many small topics, the reader needs a short list.</summary>
public static partial class StudyCatalog
{
    [GeneratedRegex(@"^\s*(Блок|Частина)\s+\d+\.\s*|\s*\([^)]*\d[^)]*\).*$")] private static partial Regex Numbering();

    private const string Ai = "AI", Angular = "Angular", Cloud = "Хмара", Containers = "Docker і Kubernetes", DevOps = "CI/CD і моніторинг", Security = "Безпека", Database = "SQL і бази даних",
        Web = "ASP.NET Core і веб", React = "React", Script = "JavaScript, TypeScript, CSS", Wpf = "WPF і MVVM", Architecture = "Архітектура і патерни", Queues = "Черги і події",
        Runtime = ".NET всередині", Async = "Async і потоки", CSharp = "C#", Practice = "Практика і debugging", Testing = "Тестування";

    /// <summary>The order in which the list shows them; anything unknown follows.</summary>
    private static readonly string[] Order =
        [CSharp, "ООП", "Колекції", "LINQ", "Винятки", Async, Runtime, Web, "Entity Framework Core", Database, Architecture, Queues, Testing, Security, React, Script, Angular, Wpf, Containers, Cloud, DevOps, "Git", Ai, Practice];

    /// <summary>Topics that mix several subjects: the question decides.</summary>
    private static readonly (string Topic, string Question, string Category)[] Mixed =
    [
        ("", @"JWT|OAuth|OWASP|SQL injection|CORS|HTTPS|authentication|authorization|захистити", Security),
        ("ASP.NET Core|Архітектура|React:", @"\bтест|протестувати|\bMock\b", Testing),
        ("React:", @"Angular:|в Angular|RxJS", Angular),
        ("ASP.NET Core", @"\bDDD\b|Clean Architecture", Architecture),
        ("ASP.NET Core|Архітектура", @"повільно|Логування", DevOps),
        ("Entity Framework Core та SQL", @"Isolation|Віконні|Пагінація", Database),
        ("Хмара", @"Docker|Kubernetes|probes", Containers),
        ("Хмара", @"canary|простежити|Terraform", DevOps),
        ("Хмара", @"RAG|AI-|tool calling", Ai),
        ("Хмара", @"SQS", Queues),
        ("всередині", @"async|lock|race|Channel", Async),
        ("всередині", @"WPF", Wpf),
        ("C#: поглиблено", @"await|async|Task|lock", Async),
        ("C#: поглиблено", @"inheritance|polymorphism", "ООП"),
        ("Поглиблені", @"interface", "ООП"),
        ("Поглиблені", @"tracking", "Entity Framework Core"),
        ("Поглиблені", @"index", Database),
        ("Поглиблені", @"garbage", Runtime),
        ("Архітектура", @"Черги", Queues),
    ];

    private static readonly (string Topic, string Category)[] Plain =
    [
        (@"^AI:", Ai), ("^React", React), ("JavaScript|TypeScript|HTML", Script), ("WPF-задач", Wpf), ("Практичн|Debugging|Поясни код|Архітектурне питання", Practice), ("WPF|MVVM", Wpf),
        ("RabbitMQ", Queues), ("Entity Framework", "Entity Framework Core"), ("SQL|Redis", Database), ("ASP.NET", Web), ("Patterns|Архітектура", Architecture),
        ("Docker", Containers), ("AWS|Хмара", Cloud), ("CI/CD", DevOps), ("Git", "Git"), ("ООП", "ООП"), ("Collections", "Колекції"), ("LINQ", "LINQ"), ("Exceptions", "Винятки"),
        ("async", Async), ("Memory|всередині", Runtime), ("C#|Delegates", CSharp),
    ];

    public static string CategoryOf(string topic, string question)
    {
        static bool Has(string text, string pattern) => pattern.Length == 0 || Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        foreach (var m in Mixed)
            if (Has(topic, m.Topic) && Has(question, m.Question)) return m.Category;
        foreach (var p in Plain)
            if (Has(topic, p.Topic)) return p.Category;
        var name = Numbering().Replace(topic, "").Trim();
        return name.Length > 0 ? name : "Інше";
    }

    public static int OrderOf(string category) => Array.IndexOf(Order, category) is >= 0 and var i ? i : Order.Length;

    /// <summary>Lower case, one kind of apostrophe, no Markdown marks around code: what the user types should be found as it is seen.</summary>
    public static string Fold(string text) => text.ToLowerInvariant().Replace('’', '\'').Replace('ʼ', '\'').Replace("`", "").Replace("*", "");

    /// <summary>Every word has to be present. Questions that have them in the title come first, otherwise the order stays.</summary>
    public static IEnumerable<StudyCard> Search(IEnumerable<StudyCard> cards, string text)
    {
        var words = Fold(text).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return words.Length == 0 ? cards : cards.Select(c => (Card: c, Rank: c.Rank(words))).Where(x => x.Rank > 0).OrderByDescending(x => x.Rank).Select(x => x.Card);
    }

    /// <summary>The next question for practice: those marked "repeat" come three times as often as new ones, known ones only when nothing else is left.</summary>
    public static StudyCard? Pick(IReadOnlyList<StudyCard> cards, StudyState state, StudyCard? current, Random random)
    {
        var others = cards.Where(c => c != current).ToList();
        if (others.Count == 0) return cards.Count > 0 ? cards[0] : null;
        StudyMark Mark(StudyCard c) => state.Marks.GetValueOrDefault(c.Entry.Question);
        var open = others.Where(c => Mark(c) != StudyMark.Known).ToList();
        if (open.Count == 0) return others[random.Next(others.Count)];
        var left = random.Next(open.Sum(Weight));
        foreach (var c in open)
            if ((left -= Weight(c)) < 0) return c;
        return open[^1];
        int Weight(StudyCard c) => Mark(c) == StudyMark.Repeat ? 3 : 1;
    }
}
