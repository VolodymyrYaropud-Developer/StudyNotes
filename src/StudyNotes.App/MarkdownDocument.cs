using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using MdBlock = Markdig.Syntax.Block;
using MdInline = Markdig.Syntax.Inlines.Inline;

namespace StudyNotes.App;

/// <summary>Renders the Markdown subset that answers use. Links and images are shown as text: notes must not load anything from the network.</summary>
public static class MarkdownDocument
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UsePipeTables().DisableHtml().Build();
    private static readonly FontFamily CodeFont = new("Cascadia Code, Consolas");

    public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached(
        "Text", typeof(string), typeof(MarkdownDocument), new PropertyMetadata("", (d, e) => ((FlowDocumentScrollViewer)d).Document = Build((string)e.NewValue)));
    public static string GetText(DependencyObject o) => (string)o.GetValue(TextProperty);
    public static void SetText(DependencyObject o, string value) => o.SetValue(TextProperty, value);

    private static Brush Resource(string key) => (Brush)Application.Current.Resources[key];

    public static FlowDocument Build(string markdown)
    {
        var document = new FlowDocument { PagePadding = new Thickness(0), FontFamily = new FontFamily("Segoe UI"), FontSize = 16, Foreground = Resource("TextBrush"), TextAlignment = TextAlignment.Left };
        foreach (var block in Markdown.Parse(markdown, Pipeline)) Add(document.Blocks, block);
        return document;
    }

    private static void Add(BlockCollection target, MdBlock block)
    {
        switch (block)
        {
            case HeadingBlock heading:
                var title = new Paragraph { FontSize = heading.Level <= 2 ? 18 : 15, FontWeight = FontWeights.SemiBold, Foreground = Resource("AccentBrush"), Margin = new Thickness(0, 14, 0, 6) };
                Add(title.Inlines, heading.Inline);
                target.Add(title);
                break;
            case ParagraphBlock paragraph:
                var p = new Paragraph { Margin = new Thickness(0, 0, 0, 10), LineHeight = 24 };
                Add(p.Inlines, paragraph.Inline);
                target.Add(p);
                break;
            case CodeBlock code:
                target.Add(new Paragraph(new Run(code.Lines.ToString()))
                {
                    FontFamily = CodeFont, FontSize = 13.5, Background = Resource("CodeBrush"), Padding = new Thickness(12), Margin = new Thickness(0, 4, 0, 12), TextAlignment = TextAlignment.Left,
                });
                break;
            case ListBlock list:
                var l = new List { MarkerStyle = list.IsOrdered ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc, Margin = new Thickness(0, 0, 0, 10), Padding = new Thickness(24, 0, 0, 0) };
                if (list.IsOrdered && int.TryParse(list.OrderedStart, out var start) && start > 0) l.StartIndex = start;
                foreach (var item in list.OfType<ListItemBlock>())
                {
                    var li = new ListItem();
                    foreach (var child in item) Add(li.Blocks, child);
                    foreach (var inner in li.Blocks.OfType<Paragraph>()) if (inner.FontFamily != CodeFont) inner.Margin = new Thickness(0, 0, 0, 4);
                    l.ListItems.Add(li);
                }
                target.Add(l);
                break;
            case Markdig.Extensions.Tables.Table table:
                target.Add(BuildTable(table));
                break;
            case ThematicBreakBlock:
                break;
            case ContainerBlock container:
                var section = new Section { Margin = new Thickness(12, 0, 0, 0) };
                foreach (var child in container) Add(section.Blocks, child);
                target.Add(section);
                break;
        }
    }

    private static System.Windows.Documents.Table BuildTable(Markdig.Extensions.Tables.Table source)
    {
        var table = new System.Windows.Documents.Table { CellSpacing = 0, Margin = new Thickness(0, 4, 0, 12), FontSize = 14 };
        var rows = new TableRowGroup();
        foreach (var row in source.OfType<Markdig.Extensions.Tables.TableRow>())
        {
            var r = new System.Windows.Documents.TableRow { FontWeight = row.IsHeader ? FontWeights.SemiBold : FontWeights.Normal };
            foreach (var cell in row.OfType<Markdig.Extensions.Tables.TableCell>())
            {
                var c = new System.Windows.Documents.TableCell { Padding = new Thickness(6, 4, 6, 4), BorderBrush = Resource("MutedBrush"), BorderThickness = new Thickness(0, 0, 0, 0.5) };
                foreach (var child in cell) Add(c.Blocks, child);
                foreach (var inner in c.Blocks.OfType<Paragraph>()) inner.Margin = new Thickness(0);
                r.Cells.Add(c);
            }
            rows.Rows.Add(r);
        }
        table.RowGroups.Add(rows);
        return table;
    }

    private static void Add(InlineCollection target, ContainerInline? source)
    {
        if (source is null) return;
        foreach (var inline in source) target.Add(Convert(inline));
    }

    private static System.Windows.Documents.Inline Convert(MdInline inline)
    {
        switch (inline)
        {
            case LiteralInline text: return new Run(text.Content.ToString());
            case CodeInline code: return new Run(code.Content) { FontFamily = CodeFont, FontSize = 14.5, Background = Resource("CodeBrush"), Foreground = Resource("AccentBrush") };
            case EmphasisInline emphasis:
                Span span = emphasis.DelimiterCount >= 2 ? new Bold() : new Italic();
                Add(span.Inlines, emphasis);
                return span;
            case LineBreakInline line: return line.IsHard ? new LineBreak() : new Run(" ");
            case HtmlEntityInline entity: return new Run(entity.Transcoded.ToString());
            case ContainerInline container:
                var plain = new Span();
                Add(plain.Inlines, container);
                return plain;
            default: return new Run(inline.ToString());
        }
    }
}
