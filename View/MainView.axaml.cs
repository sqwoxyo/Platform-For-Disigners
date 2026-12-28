using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Atelier.Controls;
using Atelier.Services;
using Atelier.ViewModels;

namespace Atelier.View;

public partial class MainView : UserControl
{
    private bool _searchHover;
    private bool _searchFocus;

    public MainView()
    {
        InitializeComponent();
        AvatarHelper.Render(AvatarHost, Session.User, 36);

        SearchBar.PointerEntered += (_, _) => { _searchHover = true; UpdateSearchBar(); };
        SearchBar.PointerExited += (_, _) => { _searchHover = false; UpdateSearchBar(); };
        SearchBox.GotFocus += (_, _) => { _searchFocus = true; UpdateSearchBar(); };
        SearchBox.LostFocus += (_, _) => { _searchFocus = false; UpdateSearchBar(); };
    }

    private void UpdateSearchBar() =>
        SearchBar.Classes.Set("active", _searchHover || _searchFocus);

    private void OnSearchKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter || e.Key == Key.Escape)
            (DataContext as MainWindowViewModel)?.HideSuggestionsCommand.Execute(null);
    }

    private void OnAvatarClick(object? sender, RoutedEventArgs e)
    {
        if (Session.User is not null) Nav.Profile();
        else Nav.Auth();
    }

    private async void OnCameraClick(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null) return;

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Поиск по изображению",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Изображения") { Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.webp" } }
            }
        });

        if (files.Count > 0 && DataContext is MainWindowViewModel vm)
            vm.ShowToast($"Поиск по изображению: {files[0].Name}");
    }

    private void OnScrimPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
            vm.CloseDetailCommand.Execute(null);
    }
}