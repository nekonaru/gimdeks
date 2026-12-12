using System.Windows;

namespace GimDeks.App.Views;

/// <summary>Shared motion tokens. Durations only animate opacity and transforms.</summary>
public static class Motion
{
    public static Duration Fast => Reduced ? Duration.Automatic : new Duration(TimeSpan.FromMilliseconds(120));
    public static Duration Normal => Reduced ? Duration.Automatic : new Duration(TimeSpan.FromMilliseconds(200));
    public static Duration Page => Reduced ? Duration.Automatic : new Duration(TimeSpan.FromMilliseconds(320));

    public static bool Reduced => SystemParameters.ClientAreaAnimation == false;
}
