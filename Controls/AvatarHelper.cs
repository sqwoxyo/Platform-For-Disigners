using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Atelier.Models;

namespace Atelier.Controls;

public static class AvatarHelper
{
    public static void Render(Panel host, User? user, double size)
    {
        host.Children.Clear();
        host.Width = size;
        host.Height = size;

        var border = new Border
        {
            CornerRadius = new Avalonia.CornerRadius(size / 2),
            ClipToBounds = true,
            Background = new SolidColorBrush(Color.Parse("#F2F2F2"))
        };

        if (user?.AvatarBlob is { Length: > 0 } bytes)
        {
            border.Child = new Image
            {
                Source = new Bitmap(new MemoryStream(bytes)),
                Stretch = Stretch.UniformToFill
            };
        }
        else if (user?.AvatarColor is { Length: > 0 } color)
        {
            border.Background = new SolidColorBrush(Color.Parse(color));
        }

        host.Children.Add(border);
    }
}