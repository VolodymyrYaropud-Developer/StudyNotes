using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Microsoft.Win32;

namespace StudyNotes.App;

public partial class MainWindow : Window
{
    private readonly NotesViewModel _model;

    public MainWindow(NotesViewModel model)
    {
        InitializeComponent();
        DataContext = _model = model;
        model.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(NotesViewModel.Selected) or nameof(NotesViewModel.Questions) && model.Selected is not null) QuestionList.ScrollIntoView(model.Selected);
        };
        Loaded += (_, _) => { if (model.Selected is not null) QuestionList.ScrollIntoView(model.Selected); QuestionList.Focus(); };
        Closing += (_, _) => model.Close();
    }

    private void OnImport(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Тека з нотатками (.md). Попередні питання буде замінено" };
        if (dialog.ShowDialog(this) == true) _model.Import(dialog.FolderName);
    }

    /// <summary>Single keys work everywhere except while typing.</summary>
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        var control = Keyboard.Modifiers == ModifierKeys.Control;
        if (control && e.Key == Key.F) { SearchBox.Focus(); SearchBox.SelectAll(); e.Handled = true; return; }
        if (control && e.Key is Key.D0 or Key.NumPad0 && control) { _model.Zoom = 100; e.Handled = true; return; }
        if (e.Key == Key.F5) { _model.ReloadCommand.Execute(null); e.Handled = true; return; }
        if (Keyboard.FocusedElement is TextBoxBase)
        {
            if (e.Key == Key.Escape) { _model.Search = ""; QuestionList.Focus(); e.Handled = true; }
            else if (e.Key is Key.Enter or Key.Down) { QuestionList.Focus(); e.Handled = true; }
            return;
        }
        if (Keyboard.Modifiers != ModifierKeys.None) return;
        // Keys, not letters: they work the same in the Ukrainian layout.
        ICommand? command = e.Key switch
        {
            Key.Space => _model.ToggleAnswerCommand,
            Key.Right => _model.NextCommand,
            Key.Left => _model.PreviousCommand,
            Key.D1 or Key.NumPad1 => _model.MarkKnownCommand,
            Key.D2 or Key.NumPad2 => _model.MarkRepeatCommand,
            Key.F => _model.ToggleFavoriteCommand,
            Key.H => _model.ToggleHidingCommand,
            Key.R => _model.PickRandomCommand,
            Key.Back => _model.GoBackCommand,
            _ => null,
        };
        if (command is null) return;
        command.Execute(null);
        e.Handled = true;
    }
}
