using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace FreqtradeControlCenter;

public sealed class AiAnalysisWindow : Window
{
    private readonly TextBox _answerBox = new()
    {
        AcceptsReturn = true,
        IsReadOnly = true,
        TextWrapping = TextWrapping.Wrap
    };

    public AiAnalysisWindow(string prompt)
    {
        Title = "AI 回测分析";
        Width = 980;
        Height = 720;
        MinWidth = 820;
        MinHeight = 560;
        Background = Brushes.White;

        var promptBox = new TextBox
        {
            Text = prompt,
            AcceptsReturn = true,
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap
        };

        var grid = new Grid
        {
            Margin = new Thickness(16),
            RowDefinitions = new RowDefinitions("Auto,2*,Auto,3*,Auto"),
            Children =
            {
                new TextBlock { Text = "发送给 AI 的问题", FontWeight = FontWeight.Bold, FontSize = 16 },
                BuildTextPanel(promptBox),
                new TextBlock { Text = "AI 回复结果", FontWeight = FontWeight.Bold, FontSize = 16, Margin = new Thickness(0, 10, 0, 0) },
                BuildTextPanel(_answerBox),
                BuildButtons(promptBox)
            }
        };

        Grid.SetRow(grid.Children[1], 1);
        Grid.SetRow(grid.Children[2], 2);
        Grid.SetRow(grid.Children[3], 3);
        Grid.SetRow(grid.Children[4], 4);
        Content = grid;
    }

    public void SetAnswer(string text)
    {
        _answerBox.Text = text;
        _answerBox.CaretIndex = _answerBox.Text?.Length ?? 0;
    }

    private static Border BuildTextPanel(TextBox textBox) =>
        new()
        {
            BorderBrush = Brushes.Gainsboro,
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 6, 0, 0),
            Child = new ScrollViewer { Content = textBox }
        };

    private StackPanel BuildButtons(TextBox promptBox)
    {
        var copyPrompt = new Button { Content = "复制问题", Padding = new Thickness(12, 7) };
        copyPrompt.Click += async (_, _) =>
        {
            if (Clipboard is not null) await Clipboard.SetTextAsync(promptBox.Text ?? "");
        };

        var copyAnswer = new Button { Content = "复制回复", Padding = new Thickness(12, 7) };
        copyAnswer.Click += async (_, _) =>
        {
            if (Clipboard is not null) await Clipboard.SetTextAsync(_answerBox.Text ?? "");
        };

        var close = new Button { Content = "关闭", Padding = new Thickness(12, 7) };
        close.Click += (_, _) => Close();

        return new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(0, 12, 0, 0),
            Children = { copyPrompt, copyAnswer, close }
        };
    }
}
