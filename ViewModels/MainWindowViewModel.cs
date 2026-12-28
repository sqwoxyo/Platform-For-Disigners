using System.Collections.ObjectModel;
using Atelier.Models;
using Atelier.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Atelier.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly List<Work> _forYou;
    private readonly List<Work> _new;
    private readonly List<Work> _all;
    private CancellationTokenSource? _toastCts;

    public ObservableCollection<Work> VisibleForYou { get; } = new();
    public ObservableCollection<Work> VisibleNew { get; } = new();
    public ObservableCollection<Work> SearchResults { get; } = new();
    public ObservableCollection<string> Suggestions { get; } = new();
    public ObservableCollection<string> Related { get; } = new();

    [ObservableProperty] private string _searchQuery = "";
    [ObservableProperty] private bool _isForYouExpanded;
    [ObservableProperty] private bool _isNewExpanded;
    [ObservableProperty] private bool _hasForYou = true;
    [ObservableProperty] private bool _hasNew = true;
    [ObservableProperty] private bool _hasResults;
    [ObservableProperty] private bool _isEmpty;
    [ObservableProperty] private bool _showSuggestions = true;
    [ObservableProperty] private bool _suggestionsVisible;
    [ObservableProperty] private bool _isDetailOpen;
    [ObservableProperty] private Work? _selectedWork;
    [ObservableProperty] private bool _isToastVisible;
    [ObservableProperty] private string _toastMessage = "";

    public MainWindowViewModel()
    {
        _forYou = Db.GetCatalog("foryou");
        _new = Db.GetCatalog("new");
        _all = _forYou.Concat(_new).ToList();
        Refresh();
    }

    partial void OnSearchQueryChanged(string value) => Refresh();
    partial void OnIsForYouExpandedChanged(bool value) => Refresh();
    partial void OnIsNewExpandedChanged(bool value) => Refresh();
    partial void OnShowSuggestionsChanged(bool value) => UpdateSuggestVisible();

    [RelayCommand] private void ToggleForYou() => IsForYouExpanded = !IsForYouExpanded;
    [RelayCommand] private void ToggleNew() => IsNewExpanded = !IsNewExpanded;
    [RelayCommand] private void ClearSearch() => SearchQuery = "";
    [RelayCommand] private void HideSuggestions() => ShowSuggestions = false;

    [RelayCommand]
    private void ApplySuggestion(string suggestion)
    {
        ShowSuggestions = false;
        SearchQuery = suggestion;
    }

    [RelayCommand]
    private void OpenWork(Work work)
    {
        ShowSuggestions = false;
        if (Session.User is not null) Db.AddHistory(Session.User.Id, work.Id);
        SelectedWork = work;
        IsDetailOpen = true;
    }

    [RelayCommand] private void CloseDetail() => IsDetailOpen = false;

    [RelayCommand]
    private void Support()
    {
        if (SelectedWork is null) return;
        SelectedWork.Supporters = Db.AddSupport(SelectedWork.Id);
        ShowToast($"Вы поддержали {SelectedWork.Author} · 100 ₽");
    }

    [RelayCommand]
    private void Order()
    {
        if (SelectedWork is null) return;
        if (Session.User is null)
        {
            ShowToast("Войдите или зарегистрируйтесь, чтобы заказать");
            Nav.Auth();
            return;
        }
        Db.AddPurchase(Session.User.Id, SelectedWork.Id);
        ShowToast($"Заказ «{SelectedWork.Title}» добавлен в покупки");
    }

    public async void ShowToast(string message)
    {
        _toastCts?.Cancel();
        _toastCts = new CancellationTokenSource();
        ToastMessage = message;
        IsToastVisible = true;
        try
        {
            await Task.Delay(2600, _toastCts.Token);
            IsToastVisible = false;
        }
        catch (TaskCanceledException) { }
    }

    private void UpdateSuggestVisible() =>
        SuggestionsVisible = ShowSuggestions && Suggestions.Count > 0 && SearchQuery.Trim().Length >= 2;

    private void Refresh()
    {
        var q = SearchQuery.Trim();

        if (q.Length == 0)
        {
            Fill(VisibleForYou, _forYou, IsForYouExpanded);
            Fill(VisibleNew, _new, IsNewExpanded);
            HasForYou = VisibleForYou.Count > 0;
            HasNew = VisibleNew.Count > 0;
            HasResults = false;
            IsEmpty = false;
            SearchResults.Clear();
            Suggestions.Clear();
            Related.Clear();
        }
        else
        {
            VisibleForYou.Clear();
            VisibleNew.Clear();
            HasForYou = false;
            HasNew = false;

            var outcome = SearchEngine.Search(_all, q);

            SearchResults.Clear();
            foreach (var w in outcome.Results) SearchResults.Add(w);
            HasResults = SearchResults.Count > 0;
            IsEmpty = !HasResults;

            Suggestions.Clear();
            foreach (var s in outcome.Suggestions) Suggestions.Add(s);

            Related.Clear();
            foreach (var r in outcome.Related) Related.Add(r);
        }

        UpdateSuggestVisible();
    }

    private static void Fill(ObservableCollection<Work> target, List<Work> source, bool expanded)
    {
        target.Clear();
        foreach (var w in expanded ? source : source.Take(4)) target.Add(w);
    }
}