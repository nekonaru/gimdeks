using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace GimDeks.App.Views;

/// <summary>
/// A TextBlock that emphasizes every match of a query: plain occurrences,
/// regex matches when enabled, or fuzzy subsequence characters as a fallback.
/// </summary>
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

    public static readonly DependencyProperty UseRegexProperty = DependencyProperty.Register(
        nameof(UseRegex), typeof(bool), typeof(HighlightTextBlock),
        new PropertyMetadata(false, OnSourceChanged));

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

    public bool UseRegex
    {
        get => (bool)GetValue(UseRegexProperty);
        set => SetValue(UseRegexProperty, value);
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

        var segments = FindSegments(text, query);
        if (segments.Count == 0)
        {
            Inlines.Add(new Run(text));
            return;
        }

        var cursor = 0;
        foreach (var (start, length) in segments)
        {
            if (start > cursor)
            {
                Inlines.Add(new Run(text[cursor..start]));
            }
            Inlines.Add(new Run(text.Substring(start, length))
            {
                FontWeight = FontWeights.Bold,
                Foreground = HighlightForeground,
                Background = HighlightBackground,
            });
            cursor = start + length;
        }
        if (cursor < text.Length)
        {
            Inlines.Add(new Run(text[cursor..]));
        }
    }

    private List<(int Start, int Length)> FindSegments(string text, string query)
    {
        var result = new List<(int, int)>();
        if (UseRegex)
        {
            try
            {
                var regex = new Regex(query,
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                    TimeSpan.FromMilliseconds(250));
                foreach (Match match in regex.Matches(text))
                {
                    if (match.Length > 0)
                    {
                        result.Add((match.Index, match.Length));
                    }
                }
            }
            catch (ArgumentException)
            {
                // Invalid pattern: no highlight.
            }
            catch (RegexMatchTimeoutException)
            {
                result.Clear();
            }
            return result;
        }

        var position = 0;
        while (position <= text.Length - query.Length)
        {
            var index = text.IndexOf(query, position, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                break;
            }
            result.Add((index, query.Length));
            position = index + query.Length;
        }
        if (result.Count > 0)
        {
            return result;
        }

        // Fuzzy fallback: highlight the subsequence characters individually.
        var queryIndex = 0;
        for (var i = 0; i < text.Length && queryIndex < query.Length; i++)
        {
            if (char.ToUpperInvariant(text[i]) == char.ToUpperInvariant(query[queryIndex]))
            {
                result.Add((i, 1));
                queryIndex++;
            }
        }
        return queryIndex == query.Length ? result : new List<(int, int)>();
    }
}
