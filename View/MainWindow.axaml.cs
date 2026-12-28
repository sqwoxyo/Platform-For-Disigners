using Avalonia.Controls;
using Atelier.Services;

namespace Atelier.View;

public partial class MainWindow : Window
{
    public static MainWindow? Instance { get; private set; }

    public MainWindow()
    {
        InitializeComponent();
        Instance = this;
        Db.Init();
        ShowMain();
    }

    public void ShowMain() => Host.Content = new MainView();
    public void ShowAuth() => Host.Content = new AuthView();
    public void ShowProfile() => Host.Content = new ProfileView();
}