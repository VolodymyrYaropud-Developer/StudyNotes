# Study Notes

A Windows desktop app for revising questions and answers kept in Markdown files. The interface is in Ukrainian.

![Main window](docs/screenshot.png)

## What it does

- imports a folder of `.md` files into SQLite
- groups questions into topics and shows how many you already know
- searches questions, their other wordings and answers; matches in the question come first
- hides answers for practice and picks random questions, those marked "repeat" three times as often
- keeps marks and favourites after a new import
- works from the keyboard, in any keyboard layout

## Run

Needs Windows and the .NET 10 SDK.

```
dotnet run --project src/StudyNotes.App
dotnet run --project tests/StudyNotes.Tests
```

The first start loads the questions from `samples/`. Data is stored in `%APPDATA%\StudyNotes`; set `STUDY_NOTES_DATA` to use another folder.

## Note format

```markdown
# Topic
## Question
<!-- also: another wording | one more -->
The answer in Markdown.
```

## Code

| Project | Contents |
|---|---|
| `StudyNotes.Core` | Markdown parser, search, question picking, SQLite storage |
| `StudyNotes.App` | WPF window (MVVM), Markdown to FlowDocument rendering |
| `StudyNotes.Tests` | xUnit tests for the parser, storage, search and progress |
