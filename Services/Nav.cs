namespace Atelier.Services;

public static class Nav
{
    public static void Main() => View.MainWindow.Instance?.ShowMain();
    public static void Auth() => View.MainWindow.Instance?.ShowAuth();
    public static void Profile() => View.MainWindow.Instance?.ShowProfile();
}