using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace GimDeks.App.Views;

/// <summary>A TextBlock that emphasizes the first case-insensitive match of a query.</summary>
public sealed class HighlightTextBlock : TextBlock
{
    private static readonly Brush HighlightBackground = new SolidColorBrush(Color.FromRgb(0x14, 0x3A, 0x34));
    private static readonly Brush HighlightForeground = new SolidColorBrush(Color.FromRgb(0x2E, 0xE6, 0xC5));

    public static readonly DependencyProperty SourceTextProperty = DependencyProperty.Register(
        nameof(SourceText), typeof(string), typeof(HighlightTextBlock),
        new PropertyMetadata("", OnSourceChanged));

    public static readonly DependencyProperty SearchQueryProperty = DependencyProperty.Register(
        nameof(SearchQuery), typeof(string), typeof(HighlightTextBlock),
        new PropertyMetadata("", OnSourceChanged));

    public string SourceText
    {
        get => (string)GetValue(SourceTextProperty);
        set => SetValue(SourceTextProperty, value);
    }

    public string SearchQuery
    {
        get => (string)GetValue(SearchQueryProperty);
        set => SetValue(SearchQueryProperty, value);
    }

    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((HighlightTextBlock)d).Rebuild();

    private void Rebuild()
    {
        Inlines.Clear();
        var text = SourceText ?? "";
        if (text.Length == 0)
        {
            return;
        }
        var query = SearchQuery ?? "";
        if (string.IsNullOrWhiteSpace(query))
        {
            Inlines.Add(new Run(text));
            return;
        }
        var index = text.IndexOf(query, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            Inlines.Add(new Run(text));
            return;
        }
        if (index > 0)
        {
            Inlines.Add(new Run(text[..index]));
        }
        Inlines.Add(new Run(text.Substring(index, query.Length))
        {
            FontWeight = FontWeights.Bold,
            Foreground = HighlightForeground,
            Background = HighlightBackground,
        });
        var rest = index + query.Length;
        if (rest < text.Length)
        {
            Inlines.Add(new Run(text[rest..]));
        }
    }
}
