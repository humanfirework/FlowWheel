using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Navigation;
using FlowWheel.Core;
using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using MarkdownBlock = Markdig.Syntax.Block;
using MarkdownList = Markdig.Syntax.ListBlock;
using WpfList = System.Windows.Documents.List;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using FontFamily = System.Windows.Media.FontFamily;
using Table = Markdig.Extensions.Tables.Table;
using TableCell = Markdig.Extensions.Tables.TableCell;
using TableRow = Markdig.Extensions.Tables.TableRow;

namespace FlowWheel.UI
{
    public partial class UpdateWindow : Wpf.Ui.Controls.FluentWindow
    {
        private readonly UpdateManager.UpdateCheckResult _result;

        public bool ShouldDownload { get; private set; }

        public UpdateWindow(UpdateManager.UpdateCheckResult result)
        {
            _result = result;
            UiResources.EnsureLoaded(ConfigManager.Current.IsDarkMode);
            InitializeComponent();

            // Application.Current.MainWindow may still reference the already-closed splash
            // window; assigning that as Owner throws. Only adopt a live, visible window.
            try
            {
                var candidate = System.Windows.Application.Current?.Windows
                    .OfType<Window>()
                    .FirstOrDefault(w => w != this && w.IsVisible && w.IsLoaded);
                if (candidate != null) Owner = candidate;
            }
            catch
            {
                // Owner is optional; SettingsWindow also assigns itself explicitly after construction.
            }

            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ThemeManager.SetWindowFrameTheme(this, ConfigManager.Current.IsDarkMode);

            string currentLabel = FindResource("UpdateCurrentLabel") as string ?? "Current:";
            VersionInfoText.Text =
                $"{_result.LatestTag}  ·  {currentLabel} v{_result.CurrentVersion.Major}.{_result.CurrentVersion.Minor}.{_result.CurrentVersion.Build}";

            string markdown = string.IsNullOrWhiteSpace(_result.ReleaseNotes)
                ? (FindResource("UpdateNoNotes") as string ?? "No release notes.")
                : _result.ReleaseNotes;
            ShowNotes(markdown);
        }

        private void ShowNotes(string markdown)
        {
            try
            {
                bool isDark = ConfigManager.Current.IsDarkMode;
                NotesViewer.Document = BuildFlowDocument(markdown, isDark);
                NotesViewer.Visibility = Visibility.Visible;
            }
            catch
            {
                // Even a malformed release body must never break the update dialog.
                var fallback = new FlowDocument(CreateParagraph(markdown, 13, FontWeights.Normal, null, 0));
                NotesViewer.Document = fallback;
                NotesViewer.Visibility = Visibility.Visible;
            }
        }

        private FlowDocument BuildFlowDocument(string markdown, bool isDark)
        {
            var pipeline = new MarkdownPipelineBuilder()
                .DisableHtml()
                .UseAdvancedExtensions()
                .UsePipeTables()
                .Build();
            var parsed = Markdown.Parse(markdown, pipeline);

            var theme = new NoteTheme(isDark);
            var document = new FlowDocument
            {
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 13.5,
                LineHeight = 21,
                PagePadding = new Thickness(18, 16, 10, 18),
                ColumnWidth = double.PositiveInfinity,
                Foreground = theme.Primary
            };

            AppendBlocks(document.Blocks, parsed, theme, compact: false);
            if (document.Blocks.Count == 0)
                document.Blocks.Add(CreateParagraph(markdown, 13, FontWeights.Normal, theme.Secondary, 0));
            return document;
        }

        private sealed class NoteTheme
        {
            public Brush Primary { get; }
            public Brush Secondary { get; }
            public Brush Accent { get; }
            public Brush CodeBackground { get; }
            public Brush Border { get; }

            public NoteTheme(bool isDark)
            {
                Primary = Resolve(isDark ? "#F2F4F8" : "#101828");
                Secondary = Resolve(isDark ? "#9AA3B4" : "#5B6575");
                Accent = Resolve(isDark ? "#6AA8FF" : "#1F6FEB");
                CodeBackground = Resolve(isDark ? "#202631" : "#E7ECF2");
                Border = Resolve(isDark ? "#2E3744" : "#DDE3EC");
            }

            private static Brush Resolve(string hex) =>
                new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }

        private static void AppendBlocks(BlockCollection target, IEnumerable<MarkdownBlock> blocks, NoteTheme theme, bool compact)
        {
            foreach (var block in blocks)
            {
                switch (block)
                {
                    case HeadingBlock heading:
                    {
                        double size = heading.Level switch { 1 => 21, 2 => 17, 3 => 15.5, _ => 14 };
                        var paragraph = new Paragraph
                        {
                            FontSize = size,
                            FontWeight = FontWeights.SemiBold,
                            Margin = new Thickness(0, heading.Level == 1 ? 0 : 14, 0, heading.Level == 1 ? 10 : 6),
                            Foreground = theme.Primary
                        };
                        AppendInlines(paragraph.Inlines, heading.Inline, theme);
                        target.Add(paragraph);
                        if (heading.Level == 1)
                        {
                            target.Add(new BlockUIContainer(new Border
                            {
                                Height = 1,
                                Background = theme.Border,
                                Margin = new Thickness(0, 0, 0, 12)
                            }));
                        }
                        break;
                    }

                    case ParagraphBlock paragraphBlock:
                    {
                        var paragraph = new Paragraph
                        {
                            Margin = new Thickness(0, 0, 0, compact ? 4 : 10),
                            Foreground = theme.Primary
                        };
                        AppendInlines(paragraph.Inlines, paragraphBlock.Inline, theme);
                        target.Add(paragraph);
                        break;
                    }

                    case MarkdownList listBlock:
                    {
                        var list = new WpfList
                        {
                            MarkerStyle = listBlock.IsOrdered ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc,
                            MarkerOffset = 2,
                            Margin = new Thickness(2, 0, 0, compact ? 4 : 10),
                            Padding = new Thickness(18, 0, 0, 0),
                            Foreground = theme.Primary
                        };
                        if (listBlock.IsOrdered && int.TryParse(listBlock.OrderedStart, out int start) && start > 0)
                            list.StartIndex = start;

                        foreach (var child in listBlock)
                        {
                            if (child is not ListItemBlock itemBlock) continue;
                            var item = new ListItem();
                            AppendBlocks(item.Blocks, itemBlock, theme, compact: true);
                            list.ListItems.Add(item);
                        }
                        target.Add(list);
                        break;
                    }

                    case QuoteBlock quote:
                    {
                        var quoteBlock = new Section
                        {
                            BorderBrush = theme.Accent,
                            BorderThickness = new Thickness(3, 0, 0, 0),
                            Padding = new Thickness(12, 2, 0, 2),
                            Margin = new Thickness(0, 2, 0, 10)
                        };
                        AppendBlocks(quoteBlock.Blocks, quote, theme, compact: true);
                        foreach (var b in quoteBlock.Blocks)
                        {
                            if (b is Paragraph p) p.Foreground = theme.Secondary;
                        }
                        target.Add(quoteBlock);
                        break;
                    }

                    case CodeBlock codeBlock:
                    {
                        string code = string.Join(Environment.NewLine, codeBlock.Lines.Lines
                            .Take(codeBlock.Lines.Count)
                            .Select(line => line.ToString())
                            .ToArray()).TrimEnd();
                        var paragraph = new Paragraph
                        {
                            Background = theme.CodeBackground,
                            FontFamily = new FontFamily("Cascadia Mono, Consolas, Courier New"),
                            FontSize = 12,
                            LineHeight = 19,
                            Margin = new Thickness(0, 4, 0, 10),
                            Padding = new Thickness(10, 8, 10, 8),
                            Foreground = theme.Primary
                        };
                        paragraph.Inlines.Add(new Run(code));
                        target.Add(paragraph);
                        break;
                    }

                    case ThematicBreakBlock:
                    {
                        target.Add(new BlockUIContainer(new Border
                        {
                            Height = 1,
                            Background = theme.Border,
                            Margin = new Thickness(0, 8, 0, 12)
                        }));
                        break;
                    }

                    case Table table:
                    {
                        // Compact text rows keep tables readable in release notes without
                        // introducing unbounded horizontal layout or external image fetches.
                        foreach (var rowObj in table)
                        {
                            if (rowObj is not TableRow mdRow) continue;
                            var cells = new List<string>();
                            foreach (var cellObj in mdRow)
                            {
                                if (cellObj is not TableCell mdCell) continue;
                                string text = ExtractCellText(mdCell);
                                cells.Add(text);
                            }
                            if (cells.Count == 0) continue;
                            var rowParagraph = new Paragraph
                            {
                                FontSize = 12.5,
                                FontWeight = mdRow.IsHeader ? FontWeights.SemiBold : FontWeights.Normal,
                                Margin = new Thickness(0, 0, 0, 4),
                                Foreground = theme.Primary
                            };
                            rowParagraph.Inlines.Add(new Run(string.Join("   ·   ", cells)));
                            target.Add(rowParagraph);
                        }
                        break;
                    }

                    case LeafBlock leaf when leaf.Inline != null:
                    {
                        var paragraph = new Paragraph
                        {
                            Margin = new Thickness(0, 0, 0, compact ? 4 : 10),
                            Foreground = theme.Primary
                        };
                        AppendInlines(paragraph.Inlines, leaf.Inline, theme);
                        target.Add(paragraph);
                        break;
                    }
                }
            }
        }

        private static string ExtractCellText(TableCell cell)
        {
            var parts = new List<string>();
            foreach (var child in cell)
            {
                if (child is LeafBlock leaf && leaf.Inline != null)
                {
                    string text = ExtractInlineText(leaf.Inline);
                    if (!string.IsNullOrWhiteSpace(text)) parts.Add(text.Trim());
                }
            }
            return string.Join(" ", parts);
        }

        private static string ExtractInlineText(ContainerInline? container)
        {
            if (container == null) return "";
            var builder = new System.Text.StringBuilder();
            for (var inline = container.FirstChild; inline != null; inline = inline.NextSibling)
            {
                switch (inline)
                {
                    case LiteralInline literal:
                        builder.Append(literal.Content.ToString());
                        break;
                    case CodeInline code:
                        builder.Append(code.Content);
                        break;
                    case LineBreakInline:
                        builder.Append(' ');
                        break;
                    case ContainerInline nested:
                        builder.Append(ExtractInlineText(nested));
                        break;
                }
            }
            return builder.ToString();
        }

        private static void AppendInlines(InlineCollection target, ContainerInline? container, NoteTheme theme)
        {
            if (container == null) return;
            for (var inline = container.FirstChild; inline != null; inline = inline.NextSibling)
            {
                switch (inline)
                {
                    case LiteralInline literal:
                        target.Add(new Run(literal.Content.ToString()));
                        break;

                    case CodeInline code:
                    {
                        var run = new Run(code.Content)
                        {
                            FontFamily = new FontFamily("Cascadia Mono, Consolas, Courier New"),
                            FontSize = 12,
                            Background = theme.CodeBackground
                        };
                        target.Add(run);
                        break;
                    }

                    case EmphasisInline emphasis:
                    {
                        var span = new Span();
                        if (emphasis.DelimiterChar == '~' || emphasis.DelimiterCount >= 2)
                            span.FontWeight = FontWeights.SemiBold;
                        else
                            span.FontStyle = FontStyles.Italic;
                        AppendInlines(span.Inlines, emphasis, theme);
                        target.Add(span);
                        break;
                    }

                    case LinkInline link:
                    {
                        if (link.IsImage)
                        {
                            // Never fetch remote images from release notes: show a quiet marker
                            // instead of turning the update dialog into a network renderer.
                            continue;
                        }
                        string url = link.Url ?? "";
                        if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                            url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                        {
                            var hyperlink = new Hyperlink
                            {
                                Foreground = theme.Accent,
                                TextDecorations = TextDecorations.Underline
                            };
                            if (Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
                                hyperlink.NavigateUri = uri;
                            AppendInlines(hyperlink.Inlines, link, theme);
                            if (hyperlink.Inlines.Count == 0) hyperlink.Inlines.Add(new Run(url));
                            hyperlink.RequestNavigate += OnHyperlinkNavigate;
                            target.Add(hyperlink);
                        }
                        else
                        {
                            var span = new Span();
                            AppendInlines(span.Inlines, link, theme);
                            target.Add(span);
                        }
                        break;
                    }

                    case AutolinkInline autolink:
                    {
                        if (Uri.TryCreate(autolink.Url, UriKind.Absolute, out Uri? uri))
                        {
                            var hyperlink = new Hyperlink(new Run(autolink.Url))
                            {
                                NavigateUri = uri,
                                Foreground = theme.Accent,
                                TextDecorations = TextDecorations.Underline
                            };
                            hyperlink.RequestNavigate += OnHyperlinkNavigate;
                            target.Add(hyperlink);
                        }
                        break;
                    }

                    case LineBreakInline:
                        target.Add(new Run(" "));
                        break;

                    case ContainerInline nested:
                        AppendInlines(target, nested, theme);
                        break;
                }
            }
        }

        private static Paragraph CreateParagraph(string text, double fontSize, FontWeight weight, Brush? foreground, double bottomMargin)
        {
            var paragraph = new Paragraph
            {
                FontSize = fontSize,
                FontWeight = weight,
                Margin = new Thickness(0, 0, 0, bottomMargin),
                Foreground = foreground ?? Brushes.LightGray
            };
            paragraph.Inlines.Add(new Run(text));
            return paragraph;
        }

        private static void OnHyperlinkNavigate(object sender, RequestNavigateEventArgs e)
        {
            e.Handled = true;
            UrlHelper.OpenExternal(e.Uri.AbsoluteUri, httpsOnly: false);
        }

        private void UpdateButton_Click(object sender, RoutedEventArgs e)
        {
            ShouldDownload = true;
            DialogResult = true;
            Close();
        }

        private void LaterButton_Click(object sender, RoutedEventArgs e)
        {
            ShouldDownload = false;
            DialogResult = false;
            Close();
        }
    }
}