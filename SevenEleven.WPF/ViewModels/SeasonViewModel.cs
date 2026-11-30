using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using SevenEleven.Core.Models;
using SevenEleven.Core.Repositories;
using SevenEleven.WPF.Commands;

namespace SevenEleven.WPF.ViewModels;

public class SeasonViewModel : INotifyPropertyChanged
{
    private readonly SeasonRepository _seasons;
    private List<SeasonProductOverview> _allProducts = new();
    private SeasonProductOverview? _selectedProduct;
    private SeasonPeriod? _selectedPeriod;
    private DateTime? _startDate;
    private DateTime? _endDate;
    private bool _isSeasonal;
    private bool _showOnlyOrderable;
    private string _message = "";
    public ObservableCollection<SeasonProductOverview> Products { get; } = new();
    public ObservableCollection<SeasonPeriod> Periods { get; } = new();
    public ICommand AddPeriodCommand { get; }
    public ICommand DeletePeriodCommand { get; }
    public ICommand RefreshCommand { get; }
    public event PropertyChangedEventHandler? PropertyChanged;
    public SeasonProductOverview? SelectedProduct
    {
        get => _selectedProduct;
        set
        {
            _selectedProduct = value;
            Changed(nameof(SelectedProduct));
            Changed(nameof(HasSelectedProduct));
            ShowSelectedProduct();
        }
    }
    public SeasonPeriod? SelectedPeriod { get => _selectedPeriod; set { _selectedPeriod = value; Changed(nameof(SelectedPeriod)); } }
    public DateTime? StartDate { get => _startDate; set { _startDate = value; Changed(nameof(StartDate)); } }
    public DateTime? EndDate { get => _endDate; set { _endDate = value; Changed(nameof(EndDate)); } }
    public bool HasSelectedProduct => SelectedProduct is not null;
    public bool IsSeasonal
    {
        get => _isSeasonal;
        set
        {
            if (value == _isSeasonal || SelectedProduct is null) return;
            ChangeSeasonal(value);
        }
    }
    public bool ShowOnlyOrderable { get => _showOnlyOrderable; set { _showOnlyOrderable = value; Changed(nameof(ShowOnlyOrderable)); FillProducts(); } }
    public string Message { get => _message; private set { _message = value; Changed(nameof(Message)); } }

    public SeasonViewModel(SeasonRepository seasons)
    {
        _seasons = seasons;
        AddPeriodCommand = new RelayCommand(AddPeriod);
        DeletePeriodCommand = new RelayCommand(DeletePeriod);
        RefreshCommand = new RelayCommand(() => LoadProducts(SelectedProduct?.ProductId));
        LoadProducts(null);
    }

    private void LoadProducts(int? selectProductId)
    {
        try
        {
            _allProducts = _seasons.GetSeasonProducts();
            FillProducts();
            SelectedProduct = Products.FirstOrDefault(p => p.ProductId == selectProductId);
        }
        catch (Exception ex) { Message = $"Kunne ikke hente varer fra databasen: {ex.Message}"; }
    }

    private void FillProducts()
    {
        var selectedId = SelectedProduct?.ProductId;
        Products.Clear();
        foreach (var product in _allProducts)
        {
            // Varebestillingen viser almindelige varer og sæsonvarer, der er i sæson nu eller snart
            if (ShowOnlyOrderable && product.SeasonStatus == "Uden for sæson") continue;
            Products.Add(product);
        }
        SelectedProduct = Products.FirstOrDefault(p => p.ProductId == selectedId);
    }

    private void ShowSelectedProduct()
    {
        Periods.Clear();
        if (SelectedProduct is not null)
            foreach (var period in SelectedProduct.SeasonPeriods) Periods.Add(period);
        _isSeasonal = SelectedProduct?.IsSeasonal ?? false;
        Changed(nameof(IsSeasonal));
        SelectedPeriod = null;
    }

    private void AddPeriod()
    {
        if (SelectedProduct is null) { Message = "Vælg en vare først."; return; }
        if (StartDate is null || EndDate is null) { Message = "Vælg både start- og slutdato."; return; }
        if (EndDate.Value.Date < StartDate.Value.Date) { Message = "Slutdatoen skal være samme dag eller efter startdatoen."; return; }
        if (SelectedProduct.SeasonPeriods.Any(p => p.Overlaps(StartDate.Value, EndDate.Value)))
        {
            Message = "Perioden overlapper med en sæson, der allerede er registreret for varen.";
            return;
        }
        try
        {
            var product = SelectedProduct;
            _seasons.AddSeasonPeriod(product.ProductId, StartDate.Value, EndDate.Value);
            Message = $"Sæson {StartDate:dd-MM-yyyy} – {EndDate:dd-MM-yyyy} er gemt for {product.ProductName}.";
            StartDate = null;
            EndDate = null;
            LoadProducts(product.ProductId);
        }
        catch (Exception ex) { Message = $"Sæsonen kunne ikke gemmes: {ex.Message}"; }
    }

    private void DeletePeriod()
    {
        if (SelectedProduct is null || SelectedPeriod is null) { Message = "Vælg den periode, der skal slettes."; return; }
        try
        {
            var product = SelectedProduct;
            var period = SelectedPeriod;
            _seasons.DeleteSeasonPeriod(period.SeasonPeriodId);
            Message = $"Sæson {period.Period} er slettet for {product.ProductName}.";
            LoadProducts(product.ProductId);
        }
        catch (Exception ex) { Message = $"Sæsonen kunne ikke slettes: {ex.Message}"; }
    }

    private void ChangeSeasonal(bool isSeasonal)
    {
        var product = SelectedProduct!;
        try
        {
            _seasons.SetSeasonal(product.ProductId, isSeasonal);
            Message = isSeasonal
                ? $"{product.ProductName} er nu en sæsonvare. Tilføj perioden, hvor varen er i sæson."
                : $"{product.ProductName} er ikke længere en sæsonvare.";
            LoadProducts(product.ProductId);
        }
        catch (Exception ex)
        {
            Message = $"Ændringen kunne ikke gemmes: {ex.Message}";
            Changed(nameof(IsSeasonal));
        }
    }

    private void Changed(string property) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}
