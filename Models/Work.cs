using CommunityToolkit.Mvvm.ComponentModel;

namespace Atelier.Models;

public partial class Work : ObservableObject
{
    public int Id { get; set; }
    public int? OwnerId { get; set; }
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string Category { get; set; } = "";
    public string Description { get; set; } = "";
    public string Tags { get; set; } = "";
    public long Price { get; set; }
    public string Section { get; set; } = "foryou";
    public byte[]? ImageBlob { get; set; }

    [ObservableProperty] private int _supporters;

    public string SearchText => $"{Title} {Author} {Category} {Tags}".ToLowerInvariant();
}