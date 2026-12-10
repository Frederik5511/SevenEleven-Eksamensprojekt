
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using SevenEleven.Core.Models;
using SevenEleven.Core.Repositories;
using SevenEleven.WPF.Commands;

namespace SevenEleven.WPF.ViewModels
{
    public class SaleViewModel : INotifyPropertyChanged
    {
        private const int StoreId = 1;

        private readonly SaleRepository _saleRepository;
        private readonly InventoryRepository _inventoryRepository;

        private InventoryOverview? _selectedProduct;
        private string _quantityText = "1";
        private string _message = "";

        public ObservableCollection<InventoryOverview> Products
        { get; } = new();

        public InventoryOverview? SelectedProduct
        {
            get => _selectedProduct;
            set
            {
                _selectedProduct = value;
                OnPropertyChanged(nameof(SelectedProduct));
            }
        }

        public string QuantityText
        {
            get => _quantityText;
            set
            {
                _quantityText = value;
                OnPropertyChanged(nameof(QuantityText));
            }
        }

        public string Message
        {
            get => _message;
            private set
            {
                _message = value;
                OnPropertyChanged(nameof(Message));
            }
        }

        public ICommand RegisterSaleCommand { get; }

        public SaleViewModel(
            SaleRepository saleRepository,
            InventoryRepository inventoryRepository)
        {
            _saleRepository = saleRepository;
            _inventoryRepository = inventoryRepository;

            RegisterSaleCommand =
                new RelayCommand(RegisterSale);

            LoadProducts();
        }

        private void LoadProducts()
        {
            try
            {
                Products.Clear();

                var products =
                    _inventoryRepository.GetInventoryOverview(StoreId);

                foreach (var product in products)
                {
                    Products.Add(product);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                Message = "Kunne ikke hente produkter fra databasen.";
            }
        }

        private void RegisterSale()
        {
            if (SelectedProduct == null)
            {
                Message = "Vælg et produkt.";
                return;
            }

            if (!int.TryParse(QuantityText, out int quantity)
                || quantity <= 0)
            {
                Message = "Indtast et gyldigt antal.";
                return;
            }

            if (quantity > SelectedProduct.Quantity)
            {
                Message = "Der er ikke nok varer på lager.";
                return;
            }

            string productName = SelectedProduct.ProductName;

            Sale sale = new Sale
            {
                StoreId = StoreId,
                SaleLines = new List<SaleLine>
                {
                    new SaleLine
                    {
                        ProductId = SelectedProduct.ProductId,
                        Quantity = quantity
                    }
                }
            };

            try
            {
                int saleId = _saleRepository.RegisterSale(sale);

                LoadProducts();
                SelectedProduct = null;
                QuantityText = "1";

                Message =
                    $"Salg #{saleId} registreret: " +
                    $"{quantity} x {productName}.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                Message = "Salget kunne ikke registreres. " +
                          "Kontrollér lagerbeholdningen.";
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }
}
