namespace SevenEleven.Core.Models;

public class StockSalesOverview
{
    public int ProductId { get; init; }
    public string ProductName { get; init; } = "";
    public string Barcode { get; init; } = "";
    public int Quantity { get; init; }
    public int MinimumStock { get; init; }
    public int SoldQuantity { get; init; }
    public decimal Revenue { get; init; }
    public int PeriodDays { get; init; }

    public bool IsBelowMinimum => Quantity < MinimumStock;

    public double SoldPerDay => PeriodDays > 0 ? (double)SoldQuantity / PeriodDays : 0;

    public string DaysLeft
    {
        get
        {
            if (Quantity == 0) return "Udsolgt";
            if (SoldQuantity == 0) return "–";
            return (Quantity / SoldPerDay).ToString("0.0");
        }
    }
}
