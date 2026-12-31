using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using StudyNotes.Core;

namespace StudyNotes.App;

public sealed record CategoryItem(string Name, int Count, int Known)
{
    public string Progress => Known == 0 ? $"{Count}" : $"{Known} / {Count}";
}

/// <summary>One row of the list. The marks change while it is shown.</summary>
public sealed partial class QuestionItem(StudyCard card, StudyMark mark, bool favorite) : ObservableObject
{
    public StudyCard Card => card;
    public string Question => card.Entry.Question;
    [ObservableProperty] private StudyMark _mark = mark;
    [ObservableProperty] private bool _favorite = favorite;
}

public sealed partial class NotesViewModel : ObservableObject
{
    public const string AllCategories = "Усі теми";
    public static IReadOnlyList<string> Filters { get; } = ["Усі", "Нові", "Повторити", "Знаю", "Обрані"];

    private readonly NoteStore _notes;
    private readonly StudyStateFile _file;
    private readonly DispatcherTimer _searchDelay = new() { Interval = TimeSpan.FromMilliseconds(150) };
    private readonly Stack<QuestionItem> _back = new();
    private List<QuestionItem> _all = [];
    private StudyState _state;
    private bool _filling, _goingBack;

    [ObservableProperty] private IReadOnlyList<CategoryItem> _categories = [];
    [ObservableProperty] private CategoryItem? _category;
    [ObservableProperty] private IReadOnlyList<QuestionItem> _questions = [];
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasQuestion), nameof(Aliases), nameof(Answer))] private QuestionItem? _selected;
    [ObservableProperty] private string _search = "";
    [ObservableProperty] private string _filter = Filters[0];
    [ObservableProperty] private bool _hideAnswers;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(AnswerHidden))] private bool _answerVisible = true;
    [ObservableProperty] private double _zoom;
    [ObservableProperty] private string _status = "";

    public bool HasQuestion => Selected is not null;
    public bool AnswerHidden => !AnswerVisible;
    public string Answer => Selected?.Card.Entry.Answer ?? "";
    public string Aliases => Selected is null ? "" : string.Join("  ·  ", Selected.Card.Entry.Aliases.Take(4));

    public NotesViewModel(NoteStore notes, StudyStateFile file)
    {
        (_notes, _file) = (notes, file);
        _state = file.Load();
        _zoom = Math.Clamp(_state.Zoom, 60, 250);
        _hideAnswers = _state.HideAnswers;
        _searchDelay.Tick += (_, _) => { _searchDelay.Stop(); Refresh(); };
        Reload();
    }

    [RelayCommand]
    private void Reload()
    {
        var last = Selected?.Question ?? _state.LastQuestion;
        _back.Clear();
        _all = _notes.Load().Select(e => new StudyCard(e)).OrderBy(c => StudyCatalog.OrderOf(c.Category)).ThenBy(c => c.Category, StringComparer.CurrentCulture)
            // The notes start with single subjects; the reader should start with the basics.
            .ThenBy(c => c.Entry.Topic.Contains("основи", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .Select(c => new QuestionItem(c, _state.Marks.GetValueOrDefault(c.Entry.Question), _state.Favorites.Contains(c.Entry.Question))).ToList();
        CountCategories();
        Refresh();
        Select(Questions.FirstOrDefault(q => q.Question.Equals(last, StringComparison.OrdinalIgnoreCase)) ?? Questions.FirstOrDefault());
    }

    /// <summary>Replaces the notes with those from the folder. A folder without questions changes nothing.</summary>
    public void Import(string folder)
    {
        var notes = NoteParser.ReadFolder(folder);
        if (notes.Count == 0) { Status = "У цій теці немає питань. Питання у файлі .md починається з «## »."; return; }
        _notes.Replace(notes);
        Reload();
    }

    private void CountCategories()
    {
        var name = Category?.Name ?? AllCategories;
        _filling = true;
        Categories = _all.GroupBy(q => q.Card.Category).Select(g => new CategoryItem(g.Key, g.Count(), g.Count(q => q.Mark == StudyMark.Known)))
            .Prepend(new(AllCategories, _all.Count, _all.Count(q => q.Mark == StudyMark.Known))).ToList();
        Category = Categories.FirstOrDefault(c => c.Name == name) ?? Categories[0];
        _filling = false;
    }

    private void Refresh()
    {
        var marked = _all.Where(q => Filter switch
        {
            "Нові" => q.Mark == StudyMark.New,
            "Повторити" => q.Mark == StudyMark.Repeat,
            "Знаю" => q.Mark == StudyMark.Known,
            "Обрані" => q.Favorite,
            _ => true,
        }).ToList();
        var everywhere = Category is null || Category.Name == AllCategories;
        var found = Find(everywhere ? marked : marked.Where(q => q.Card.Category == Category!.Name));
        // A search in the wrong topic should still lead to the question.
        var widened = found.Count == 0 && !everywhere && Search.Trim().Length > 0 && (found = Find(marked)).Count > 0;
        var selected = Selected;
        _filling = true;
        Questions = found;
        _filling = false;
        var stays = selected is not null && found.Contains(selected);
        if (selected is not null && !stays && !_goingBack) _back.Push(selected);
        Select(stays ? selected : found.FirstOrDefault());
        Status = _all.Count == 0 ? "База порожня. Натисни «Імпорт» і вибери теку з файлами .md." : found.Count == 0 ? "Нічого не знайдено" : widened ? $"У цій темі немає. З усіх тем: {found.Count}" : $"Питань: {found.Count}";
    }

    private List<QuestionItem> Find(IEnumerable<QuestionItem> items)
    {
        var byCard = items.ToDictionary(q => q.Card);
        return StudyCatalog.Search(byCard.Keys, Search).Select(c => byCard[c]).ToList();
    }

    private void Select(QuestionItem? item)
    {
        if (Selected != item) Selected = item;
    }

    partial void OnCategoryChanged(CategoryItem? value) { if (!_filling && value is not null) Refresh(); }
    partial void OnFilterChanged(string value) => Refresh();
    partial void OnSearchChanged(string value) { _searchDelay.Stop(); _searchDelay.Start(); }
    partial void OnHideAnswersChanged(bool value) { AnswerVisible = !value; Keep(_state with { HideAnswers = value }); }
    partial void OnSelectedChanged(QuestionItem? oldValue, QuestionItem? newValue)
    {
        // The list clears its selection while it gets new rows; that is not the user's choice.
        if (_filling) return;
        if (oldValue is not null && !_goingBack) _back.Push(oldValue);
        AnswerVisible = !HideAnswers;
    }

    [RelayCommand] private void ToggleHiding() => HideAnswers = !HideAnswers;
    [RelayCommand] private void ToggleAnswer() => AnswerVisible = !AnswerVisible;
    [RelayCommand] private void Next() => Move(1);
    [RelayCommand] private void Previous() => Move(-1);

    private void Move(int step)
    {
        if (Questions.Count == 0) return;
        var at = Selected is null ? -1 : Questions.ToList().IndexOf(Selected);
        Select(Questions[Math.Clamp(at + step, 0, Questions.Count - 1)]);
    }

    [RelayCommand]
    private void PickRandom()
    {
        var card = StudyCatalog.Pick(Questions.Select(q => q.Card).ToList(), _state, Selected?.Card, Random.Shared);
        Select(Questions.FirstOrDefault(q => q.Card == card));
    }

    [RelayCommand]
    private void GoBack()
    {
        while (_back.TryPop(out var item))
        {
            if (item == Selected) continue;
            _goingBack = true;
            try
            {
                if (!Questions.Contains(item)) ShowEverything();
                Select(item);
            }
            finally { _goingBack = false; }
            return;
        }
    }

    private void ShowEverything()
    {
        Search = "";
        _searchDelay.Stop();
        _filling = true;
        Category = Categories[0];
        _filling = false;
        if (Filter != Filters[0]) Filter = Filters[0]; else Refresh();
    }

    [RelayCommand] private void MarkKnown() => Mark(StudyMark.Known);
    [RelayCommand] private void MarkRepeat() => Mark(StudyMark.Repeat);

    /// <summary>Marking the same way again takes the mark off.</summary>
    private void Mark(StudyMark mark)
    {
        if (Selected is not { } item) return;
        item.Mark = item.Mark == mark ? StudyMark.New : mark;
        if (item.Mark == StudyMark.New) _state.Marks.Remove(item.Question); else _state.Marks[item.Question] = item.Mark;
        Keep(_state);
        CountCategories();
    }

    [RelayCommand]
    private void ToggleFavorite()
    {
        if (Selected is not { } item) return;
        item.Favorite = !item.Favorite;
        if (item.Favorite) _state.Favorites.Add(item.Question); else _state.Favorites.Remove(item.Question);
        Keep(_state);
    }

    private void Keep(StudyState state) => _file.Save(_state = state);

    public void Close() => Keep(_state with { LastQuestion = Selected?.Question, Zoom = Zoom });
}
