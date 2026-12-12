using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SevenEleven.Core.Models;
using SevenEleven.WPF.ViewModels;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace SevenEleven.WPF.Views
{
    /// <summary>
    /// Interaction logic for InventoryView.xaml
    /// </summary>
    public partial class InventoryView : UserControl
    {
        private int? _valueBeforeEdit;
        private InventoryField? _editingField;

        private enum InventoryField
        {
            Quantity,
            MinimumStock
        }

        public InventoryView()
        {
            InitializeComponent();
        }

        private void InventoryGrid_BeginningEdit(object sender, DataGridBeginningEditEventArgs e)
        {
            _valueBeforeEdit = null;
            _editingField = null;

            if (ReferenceEquals(e.Column, QuantityColumn))
                _editingField = InventoryField.Quantity;
            else if (ReferenceEquals(e.Column, MinimumStockColumn))
                _editingField = InventoryField.MinimumStock;
            else
            {
                e.Cancel = true;
                return;
            }

            if (e.Row.Item is InventoryOverview item)
                _valueBeforeEdit = _editingField == InventoryField.Quantity ? item.Quantity : item.MinimumStock;
        }

        private void InventoryGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.EditAction != DataGridEditAction.Commit || _editingField is null)
                return;

            bool editingQuantity = _editingField == InventoryField.Quantity;
            if ((editingQuantity && !ReferenceEquals(e.Column, QuantityColumn)) ||
                (!editingQuantity && !ReferenceEquals(e.Column, MinimumStockColumn)))
                return;

            if (e.Row.Item is not InventoryOverview item || _valueBeforeEdit is not int oldValue)
                return;

            if (e.EditingElement is not TextBox editor || !int.TryParse(editor.Text, out int newValue) || newValue < 0)
            {
                e.Cancel = true;
                if (editingQuantity) item.Quantity = oldValue;
                else item.MinimumStock = oldValue;
                MessageBox.Show(Window.GetWindow(this), "Værdien skal være et heltal, der er 0 eller større.", "Ugyldigt antal", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (newValue == oldValue)
                return;

            string fieldName = editingQuantity ? "antal" : "minimumsantal";
            MessageBoxResult confirmation = MessageBox.Show(
                Window.GetWindow(this),
                $"Er du sikker på, at du vil ændre {item.ProductName}s {fieldName} fra {oldValue} til {newValue}?",
                "Bekræft ændring af lager",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmation != MessageBoxResult.Yes)
            {
                e.Cancel = true;
                CancelCellEdit(item, oldValue, editingQuantity);
                return;
            }

            try
            {
                if (DataContext is InventoryViewModel viewModel)
                {
                    if (editingQuantity) viewModel.UpdateInventoryQuantity(item, newValue);
                    else viewModel.UpdateInventoryMinimumStock(item, newValue);
                }
                else
                    throw new InvalidOperationException("Lageroversigten kunne ikke gemme ændringen.");
            }
            catch (Exception ex)
            {
                e.Cancel = true;
                CancelCellEdit(item, oldValue, editingQuantity);
                MessageBox.Show(Window.GetWindow(this), $"Lagerændringen kunne ikke gemmes: {ex.Message}", "Fejl ved opdatering", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _valueBeforeEdit = null;
                _editingField = null;
            }
        }

        private void CancelCellEdit(InventoryOverview item, int oldValue, bool editingQuantity)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (editingQuantity) item.Quantity = oldValue;
                else item.MinimumStock = oldValue;
                InventoryGrid.CancelEdit(DataGridEditingUnit.Cell);
            }));
        }
    }
}
