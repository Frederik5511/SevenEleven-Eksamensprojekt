using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using SevenEleven.Core.Models;
using SevenEleven.Core.Repositories;
using SevenEleven.WPF.Commands;

namespace SevenEleven.WPF.ViewModels;

public class StockSalesViewModel : INotifyPropertyChanged
{
    private const int StoreId = 1;
    private readonly ReportRepository _reports;
    private List<StockSalesOverview> _allItems = new();
    private DateTime? _fromDate = DateTime.Today.AddDays(-6);
    private DateTime? _toDate = DateTime.Today;
    private string _searchText = "";
    private bool _showOnlyBelowMinimum;
    private string _message = "";
    public ObservableCollection<StockSalesOverview> Items { get; } = new();
    public ICommand ShowCommand { get; }
    public event PropertyChangedEventHandler? PropertyChanged;

    public DateTime? FromDate { get => _fromDate; set { _fromDate = value; Changed(nameof(FromDate)); } }
    public DateTime? ToDate { get => _toDate; set { _toDate = value; Changed(nameof(ToDate)); } }
    public string SearchText { get => _searchText; set { _searchText = value ?? ""; Changed(nameof(SearchText)); ApplyFilter(); } }
    public bool ShowOnlyBelowMinimum { get => _showOnlyBelowMinimum; set { _showOnlyBelowMinimum = value; Changed(nameof(ShowOnlyBelowMinimum)); ApplyFilter(); } }
    public string Message { get => _message; private set { _message = value; Changed(nameof(Message)); } }

    public int TotalSold => _allItems.Sum(i => i.SoldQuantity);
    public decimal TotalRevenue => _allItems.Sum(i => i.Revenue);
    public int BelowMinimumCount => _allItems.Count(i => i.IsBelowMinimum);
    public string BelowMinimumNames => BelowMinimumCount == 0 ? "Ingen varer under minimum" : string.Join(", ", _allItems.Where(i => i.IsBelowMinimum).Select(i => i.ProductName));
    public string TopSeller => _allItems.FirstOrDefault(i => i.SoldQuantity > 0)?.ProductName ?? "–";
    public string TopSellerDetails
    {
        get
        {
            var top = _allItems.FirstOrDefault(i => i.SoldQuantity > 0);
            return top is null ? "Intet salg i perioden" : $"{top.SoldQuantity} stk. · {top.SoldPerDay:0.0} pr. dag";
        }
    }

    public StockSalesViewModel(ReportRepository reports)
    {
        _reports = reports;
        ShowCommand = new RelayCommand(Load);
        Load();
    }

    private void Load()
    {
        if (FromDate is null || ToDate is null) { Message = "Vælg både en fra-dato og en til-dato."; return; }
        if (ToDate.Value.Date < FromDate.Value.Date) { Message = "Til-datoen må ikke ligge før fra-datoen."; return; }

        try
        {
            _allItems = _reports.GetStockAndSales(StoreId, FromDate.Value, ToDate.Value);
            ApplyFilter();
            Changed(nameof(TotalSold));
            Changed(nameof(TotalRevenue));
            Changed(nameof(BelowMinimumCount));
            Changed(nameof(BelowMinimumNames));
            Changed(nameof(TopSeller));
            Changed(nameof(TopSellerDetails));
            int days = (ToDate.Value.Date - FromDate.Value.Date).Days + 1;
            Message = $"Viser lager nu og salg fra {FromDate:dd-MM-yyyy} til og med {ToDate:dd-MM-yyyy} ({days} dage). Dage tilbage = lager ÷ gennemsnitligt salg pr. dag.";
        }
        catch (Exception ex)
        {
            Message = $"Kunne ikke hente lager og salg: {ex.Message}";
        }
    }

    private void ApplyFilter()
    {
        Items.Clear();
        foreach (var item in _allItems)
        {
            if (ShowOnlyBelowMinimum && !item.IsBelowMinimum) continue;
            if (!string.IsNullOrWhiteSpace(SearchText)
                && !item.ProductName.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                && !item.Barcode.Contains(SearchText, StringComparison.OrdinalIgnoreCase)) continue;
            Items.Add(item);
        }
    }

    private void Changed(string propertyName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
