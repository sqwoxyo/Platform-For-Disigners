using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Atelier.Controls;
using Atelier.Models;
using Atelier.Services;

namespace Atelier.View;

public partial class ProfileView : UserControl
{
    private bool _pE, _hE, _cE;
    private byte[]? _newImage;
    private Work? _editing;
    private CancellationTokenSource? _toastCts;

    public ProfileView()
    {
        InitializeComponent();
        if (Session.User is null) { Nav.Auth(); return; }
        NameTxt.Text = Session.User.Name;
        AvatarHelper.Render(AvatarHost, Session.User, 72);
        Refresh();
    }

    private void Refresh()
    {
        var u = Session.User!;
        Fill(PurchasedItems, PurchasedEmpty, Db.GetPurchased(u.Id), _pE);
        Fill(HistoryItems, HistoryEmpty, Db.GetHistory(u.Id), _hE);
        Fill(CreatedItems, CreatedEmpty, Db.GetCreated(u.Id), _cE);

        Arrow(_pE, PHeadMore, PHeadLess);
        Arrow(_pE, PViewMore, PViewLess);
        Arrow(_hE, HHeadMore, HHeadLess);
        Arrow(_hE, HViewMore, HViewLess);
        Arrow(_cE, CHeadMore, CHeadLess);
        Arrow(_cE, CViewMore, CViewLess);
    }

    private static void Arrow(bool expanded, TextBlock more, TextBlock less)
    {
        more.IsVisible = !expanded;
        less.IsVisible = expanded;
    }

    private static void Fill(ItemsControl items, TextBlock empty, List<Work> list, bool expanded)
    {
        items.ItemsSource = expanded ? list : list.Take(5).ToList();
        empty.IsVisible = list.Count == 0;
    }

    private void OnMorePurchased(object? sender, RoutedEventArgs e) { _pE = !_pE; Refresh(); }
    private void OnMoreHistory(object? sender, RoutedEventArgs e) { _hE = !_hE; Refresh(); }
    private void OnMoreCreated(object? sender, RoutedEventArgs e) { _cE = !_cE; Refresh(); }

    private void OnHome(object? sender, RoutedEventArgs e) => Nav.Main();
    private void OnSettings(object? sender, RoutedEventArgs e) => ShowToast("Настройки появятся позже");

    private void OnCreate(object? sender, RoutedEventArgs e)
    {
        _editing = null;
        _newImage = null;
        NewImage.Source = null;
        NewImageHint.IsVisible = true;
        NewTitle.Text = "";
        NewCaption.Text = "";
        NewPrice.Text = "";
        WorkErr.IsVisible = false;
        ModalTitle.Text = "Новая работа";
        SubmitWorkBtn.Content = "Создать";
        WorkModal.IsVisible = true;
    }

    private void OnCreatedClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Work work }) return;
        _editing = work;
        _newImage = null;
        NewImage.Source = work.ImageBlob is { Length: > 0 } b ? new Bitmap(new MemoryStream(b)) : null;
        NewImageHint.IsVisible = work.ImageBlob is null or { Length: 0 };
        NewTitle.Text = work.Title;
        NewCaption.Text = work.Description;
        NewPrice.Text = work.Price.ToString();
        WorkErr.IsVisible = false;
        ModalTitle.Text = "Изменить работу";
        SubmitWorkBtn.Content = "Сохранить";
        WorkModal.IsVisible = true;
    }

    private void OnWorkCancel(object? sender, RoutedEventArgs e) => WorkModal.IsVisible = false;
    private void OnWorkCancel(object? sender, PointerPressedEventArgs e) => WorkModal.IsVisible = false;

    private async void OnPickImage(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null) return;
        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Изображение работы",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Изображения") { Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.webp" } }
            }
        });
        if (files.Count == 0) return;

        await using var stream = await files[0].OpenReadAsync();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms);
        _newImage = ms.ToArray();
        NewImage.Source = new Bitmap(new MemoryStream(_newImage));
        NewImageHint.IsVisible = false;
    }

    private void OnWorkSubmit(object? sender, RoutedEventArgs e)
    {
        var title = NewTitle.Text?.Trim() ?? "";
        if (title.Length == 0) { WorkErr.Text = "Введите название"; WorkErr.IsVisible = true; return; }

        var priceText = (NewPrice.Text ?? "").Replace(" ", "").Replace(",", "");
        if (priceText.Length == 0) priceText = "0";
        if (!long.TryParse(priceText, out var price) || price < 0)
        {
            WorkErr.Text = "Цена — целое число от 0";
            WorkErr.IsVisible = true;
            return;
        }

        var caption = NewCaption.Text?.Trim() ?? "";

        if (_editing is null)
        {
            if (_newImage is null) { WorkErr.Text = "Выберите изображение"; WorkErr.IsVisible = true; return; }
            Db.CreateWork(Session.User!.Id, Session.User.Name, title, caption, price, _newImage);
            ShowToast($"Работа «{title}» опубликована");
        }
        else
        {
            Db.UpdateWork(_editing.Id, title, caption, price, _newImage);
            ShowToast($"Работа «{title}» обновлена");
        }

        WorkModal.IsVisible = false;
        Refresh();
    }

    private void OnAvatarClick(object? sender, RoutedEventArgs e)
    {
        AvatarHelper.Render(AvatarPreview, Session.User, 96);
        AvatarModal.IsVisible = true;
    }

    private void OnAvatarClose(object? sender, RoutedEventArgs e) => AvatarModal.IsVisible = false;
    private void OnAvatarClose(object? sender, PointerPressedEventArgs e) => AvatarModal.IsVisible = false;

    private void ApplyAvatar()
    {
        AvatarHelper.Render(AvatarHost, Session.User, 72);
        AvatarHelper.Render(AvatarPreview, Session.User, 96);
    }

    private void OnPreset(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string color }) return;
        Db.SetAvatarColor(Session.User!.Id, color);
        Session.User.AvatarColor = color;
        Session.User.AvatarBlob = null;
        ApplyAvatar();
        ShowToast("Аватар обновлён");
    }

    private async void OnPickAvatar(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null) return;
        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Аватар",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Изображения") { Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.webp" } }
            }
        });
        if (files.Count == 0) return;

        await using var stream = await files[0].OpenReadAsync();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms);
        var bytes = ms.ToArray();

        Db.SetAvatarBlob(Session.User!.Id, bytes);
        Session.User.AvatarBlob = bytes;
        Session.User.AvatarColor = null;
        ApplyAvatar();
        ShowToast("Аватар обновлён");
    }

    private void OnAvatarReset(object? sender, RoutedEventArgs e)
    {
        Db.ClearAvatar(Session.User!.Id);
        Session.User.AvatarColor = null;
        Session.User.AvatarBlob = null;
        ApplyAvatar();
        ShowToast("Аватар сброшен");
    }

    private async void ShowToast(string message)
    {
        _toastCts?.Cancel();
        _toastCts = new CancellationTokenSource();
        ToastTxt.Text = message;
        Toast.Classes.Add("show");
        try
        {
            await Task.Delay(2400, _toastCts.Token);
            Toast.Classes.Remove("show");
        }
        catch (TaskCanceledException) { }
    }
}