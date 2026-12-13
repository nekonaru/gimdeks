using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GimDeks.App.Services;

namespace GimDeks.App.Views;

public partial class StatisticsPage : UserControl
{
    public StatisticsPage()
    {
        InitializeComponent();
    }

    private void ExportChart_OnClick(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "PNG image (*.png)|*.png",
            FileName = "gimdeks-capacity.png",
            Title = Loc.Get("Ui_Stats_ExportChartTitle"),
        };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var panel = SharesPanel;
            panel.Measure(new Size(640, double.PositiveInfinity));
            panel.Arrange(new Rect(panel.DesiredSize));
            var width = Math.Max(1, (int)Math.Ceiling(panel.DesiredSize.Width));
            var height = Math.Max(1, (int)Math.Ceiling(panel.DesiredSize.Height));
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
            {
                context.DrawRectangle(
                    new SolidColorBrush(Color.FromRgb(0x1B, 0x24, 0x28)),
                    null,
                    new Rect(0, 0, width, height));
            }
            bitmap.Render(visual);
            bitmap.Render(panel);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Create(dialog.FileName);
            encoder.Save(stream);
        }
        catch (Exception exception)
        {
            CrashLog.Write(exception);
        }
    }
}
