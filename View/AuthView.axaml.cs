using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Atelier.Models;
using Atelier.Services;

namespace Atelier.View;

public partial class AuthView : UserControl
{
    private bool _register = true;
    private CancellationTokenSource? _toastCts;

    public AuthView()
    {
        InitializeComponent();
        ApplyMode();
    }

    private void ApplyMode()
    {
        TitleTxt.Text = _register ? "RegistratioN" : "Log-In";
        RepeatBox.IsVisible = _register;
        SubmitBtn.Content = _register ? "Создать аккаунт" : "Войти";
        SwitchTxt.Text = _register ? "Already have an account? Log-In!" : "Don't have account? Register!";
        Err.IsVisible = false;
    }

    private void OnSwitch(object? sender, RoutedEventArgs e)
    {
        _register = !_register;
        ApplyMode();
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) OnSubmit(sender, e);
    }

    private void Fail(string message)
    {
        Err.Text = message;
        Err.IsVisible = true;
    }

    private void OnSubmit(object? sender, RoutedEventArgs e)
    {
        var login = LoginBox.Text?.Trim() ?? "";
        var pass = PassBox.Text ?? "";

        if (login.Length < 3) { Fail("Логин — минимум 3 символа"); return; }
        if (pass.Length < 4) { Fail("Пароль — минимум 4 символа"); return; }

        User? user;
        if (_register)
        {
            if (pass != (RepeatBox.Text ?? "")) { Fail("Пароли не совпадают"); return; }
            var (ok, error, created) = Db.Register(login, pass);
            if (!ok) { Fail(error); return; }
            user = created;
        }
        else
        {
            user = Db.Login(login, pass);
            if (user is null) { Fail("Неверный логин или пароль"); return; }
        }

        Session.User = user;
        Nav.Profile();
    }

    private void OnSocial(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string name })
            ShowToast($"Вход через {name} появится позже");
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