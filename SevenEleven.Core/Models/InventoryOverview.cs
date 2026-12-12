
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SevenEleven.Core.Models
{
    public class InventoryOverview : INotifyPropertyChanged
    {
        private int _quantity;
        private int _minimumStock;
        private DateTime _lastUpdated;

        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public string Barcode { get; set; } = "";
        public int Quantity
        {
            get => _quantity;
            set
            {
                if (_quantity == value) return;
                _quantity = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsBelowMinimum));
                OnPropertyChanged(nameof(StockStatus));
            }
        }
        public int MinimumStock
        {
            get => _minimumStock;
            set
            {
                if (_minimumStock == value) return;
                _minimumStock = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsBelowMinimum));
                OnPropertyChanged(nameof(StockStatus));
            }
        }
        public DateTime LastUpdated
        {
            get => _lastUpdated;
            set
            {
                if (_lastUpdated == value) return;
                _lastUpdated = value;
                OnPropertyChanged();
            }
        }
        public decimal PurchasePrice { get; set; }

        public bool IsBelowMinimum =>
            Quantity < MinimumStock;

        public string StockStatus => IsBelowMinimum ? "Under minimum" : "På niveau";

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
