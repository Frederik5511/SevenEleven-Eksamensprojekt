
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows.Data;
using SevenEleven.Core.Models;
using SevenEleven.Core.Repositories;
using Microsoft.Data.SqlClient;
using System.Windows.Input;
using SevenEleven.WPF.Commands;

namespace SevenEleven.WPF.ViewModels
{
    public class InventoryViewModel : INotifyPropertyChanged
    {
        private readonly InventoryRepository _repository;
        private string _searchText = "";
        private int _currentStoreId = 1;

        private InventoryOverview? _selectedInventory;

        // UC3
        private bool _isReceiptFormVisible;
        private string _receivedQuantityText = "";
        private string _receiptMessage = "";
        private bool _receiptMessageIsError;

        public ObservableCollection<InventoryOverview> InventoryItems
        { get; } = new();

        public ICollectionView FilteredInventory { get; }

        public string EmptyMessage { get; private set; }
            = "Ingen produkter fundet";

        public ICommand RefreshCommand { get; }

        // UC3 commands
        public ICommand ShowReceiptFormCommand { get; }
        public ICommand ConfirmReceiptCommand { get; }
        public ICommand CancelReceiptCommand { get; }

        public string SearchText
        {
            get => _searchText;

            set
            {
                if (_searchText == value)
                    return;

                _searchText = value ?? "";

                OnPropertyChanged(nameof(SearchText));
                FilteredInventory.Refresh();
            }
        }

        // UC3 vis varemodtagelsesformular
        public bool IsReceiptFormVisible
        {
            get => _isReceiptFormVisible;
            set
            {
                if (_isReceiptFormVisible == value)
                    return;

                _isReceiptFormVisible = value;
                OnPropertyChanged(nameof(IsReceiptFormVisible));
            }
        }

        // UC3 indtastet modtaget mængde
        public string ReceivedQuantityText
        {
            get => _receivedQuantityText;
            set
            {
                if (_receivedQuantityText == value)
                    return;

                _receivedQuantityText = value ?? "";
                OnPropertyChanged(nameof(ReceivedQuantityText));
            }
        }

        // UC3 bekræftelse og fejlmeddelelse
        public string ReceiptMessage
        {
            get => _receiptMessage;
            private set
            {
                if (_receiptMessage == value)
                    return;

                _receiptMessage = value;
                OnPropertyChanged(nameof(ReceiptMessage));
            }
        }

        public bool ReceiptMessageError
        {
            get => _receiptMessageIsError;
            private set
            {
                _receiptMessageIsError = value;
                OnPropertyChanged(nameof(ReceiptMessageError));
            }
        }

        public InventoryOverview? SelectedInventory
        {
            get => _selectedInventory;

            set
            {
                if (_selectedInventory == value)
                    return;

                _selectedInventory = value;
                OnPropertyChanged(nameof(SelectedInventory));

                // UC3: Skift af produkt nulstiller formularen
                IsReceiptFormVisible = false;
                ReceivedQuantityText = "";
                ReceiptMessage = "";
            }
        }

        public InventoryViewModel(InventoryRepository repository)
        {
            _repository = repository;

            FilteredInventory =
                CollectionViewSource.GetDefaultView(InventoryItems);

            FilteredInventory.Filter = FilterItem;

            RefreshCommand = new RelayCommand(
                () => LoadInventory(_currentStoreId));

            // UC3
            ShowReceiptFormCommand =
                new RelayCommand(ShowReceiptForm);

            ConfirmReceiptCommand =
                new RelayCommand(ConfirmReceipt);

            CancelReceiptCommand =
                new RelayCommand(CancelReceipt);
        }

        public void LoadInventory(int storeId)
        {
            _currentStoreId = storeId;
            SelectedInventory = null;
            InventoryItems.Clear();

            EmptyMessage = "Ingen produkter fundet";
            OnPropertyChanged(nameof(EmptyMessage));

            try
            {
                List<InventoryOverview> items =
                    _repository.GetInventoryOverview(storeId);

                foreach (InventoryOverview item in items)
                {
                    InventoryItems.Add(item);
                }
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                EmptyMessage =
                    "Kunne ikke hente lagerbeholdningen. " +
                    "Kontrollér forbindelsen til SQL Server.";

                OnPropertyChanged(nameof(EmptyMessage));
            }
        }

        // UC3: Vis varemodtagelsesformular
        private void ShowReceiptForm()
        {
            if (SelectedInventory == null)
                return;

            ReceivedQuantityText = "";
            ReceiptMessage = "";
            ReceiptMessageError = false;
            IsReceiptFormVisible = true;
        }

        private void CancelReceipt()
        {
            IsReceiptFormVisible = false;
            ReceivedQuantityText = "";
            ReceiptMessage = "";
        }

        // UC3: Valider modtaget antal
        private bool TryValidateReceivedQuantity(out int quantity)
        {
            return int.TryParse(ReceivedQuantityText, out quantity)
                   && quantity > 0;
        }

        // UC3: Bekræft varemodtagelse
        private void ConfirmReceipt()
        {
            if (SelectedInventory == null)
                return;

            if (!TryValidateReceivedQuantity(out int quantity))
            {
                ReceiptMessage = "Indtast venligst et gyldigt antal.";
                ReceiptMessageError = true;
                return;
            }

            int productId = SelectedInventory.ProductId;

            try
            {
                Inventory? inventory =
                    _repository.GetInventoryByProduct(
                        _currentStoreId, productId);

                if (inventory == null)
                {
                    ReceiptMessage =
                        "Kunne ikke finde produktet i lagerbeholdningen.";

                    ReceiptMessageError = true;
                    return;
                }

                inventory.AddQuantity(quantity);
                _repository.SaveInventoryChange(inventory);

                int newQuantity = inventory.Quantity;

                // Genindlæs lageroversigten
                LoadInventory(_currentStoreId);

                SelectedInventory = InventoryItems.FirstOrDefault(
                    i => i.ProductId == productId);

                ReceiptMessageError = false;

                ReceiptMessage =
                    $"Modtaget {quantity} stk. " +
                    $"Nyt antal: {newQuantity} stk.";
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                ReceiptMessage =
                    "Kunne ikke opdatere lagerbeholdningen. " +
                    "Kontrollér forbindelsen til SQL Server.";

                ReceiptMessageError = true;
            }
        }
        public void UpdateInventoryQuantity(InventoryOverview item, int newQuantity)
        {
            if (newQuantity < 0)
                throw new ArgumentOutOfRangeException(nameof(newQuantity), "Antallet må ikke være negativt.");

            DateTime updatedAt = _repository.UpdateInventoryQuantity(1, item.ProductId, newQuantity);
            item.Quantity = newQuantity;
            item.LastUpdated = updatedAt;
        }

        public void UpdateInventoryMinimumStock(InventoryOverview item, int newMinimumStock)
        {
            if (newMinimumStock < 0)
                throw new ArgumentOutOfRangeException(nameof(newMinimumStock), "Minimumsantallet må ikke være negativt.");

            DateTime updatedAt = _repository.UpdateInventoryMinimumStock(1, item.ProductId, newMinimumStock);
            item.MinimumStock = newMinimumStock;
            item.LastUpdated = updatedAt;
        }

        private bool FilterItem(object obj)
        {
            if (obj is not InventoryOverview item)
                return false;

            if (string.IsNullOrWhiteSpace(SearchText))
                return true;

            return item.ProductName.Contains(
                       SearchText,
                       StringComparison.OrdinalIgnoreCase)
                   || item.Barcode.Contains(
                       SearchText,
                       StringComparison.OrdinalIgnoreCase);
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
