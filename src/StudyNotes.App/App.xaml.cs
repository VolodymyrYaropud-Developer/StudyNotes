using System.IO;
using System.Windows;
using StudyNotes.Core;

namespace StudyNotes.App;

public partial class App : Application
{
    private const string Title = "Питання та відповіді";

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, x) =>
        {
            MessageBox.Show(x.Exception.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            x.Handled = true;
        };
        try
        {
            var folder = Environment.GetEnvironmentVariable("STUDY_NOTES_DATA")
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StudyNotes");
            var store = new NoteStore(folder);
            var samples = Path.Combine(AppContext.BaseDirectory, "samples");
            if (!store.Exists && Directory.Exists(samples)) store.Replace(NoteParser.ReadFolder(samples));
            MainWindow = new MainWindow(new NotesViewModel(store, new StudyStateFile(folder)));
            MainWindow.Show();
        }
        catch (Exception error)
        {
            MessageBox.Show($"Не вдалося запустити: {error.Message}", Title, MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
