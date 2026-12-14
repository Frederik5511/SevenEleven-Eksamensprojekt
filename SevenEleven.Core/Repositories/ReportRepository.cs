using System.Data;
using Microsoft.Data.SqlClient;
using SevenEleven.Core.Models;

namespace SevenEleven.Core.Repositories;

public class ReportRepository(string connectionString)
{
    public List<StockSalesOverview> GetStockAndSales(int storeId, DateTime from, DateTime to)
    {
        if (to.Date < from.Date)
            throw new ArgumentException("Til-datoen må ikke ligge før fra-datoen.");

        int periodDays = (to.Date - from.Date).Days + 1;

        string sql = @"
SELECT p.ProductId, p.Name, p.Barcode, i.Quantity, i.MinimumStock,
       ISNULL(s.SoldQuantity, 0) AS SoldQuantity,
       ISNULL(s.Revenue, 0)      AS Revenue
FROM Inventory i
JOIN Product p ON p.ProductId = i.ProductId
LEFT JOIN (
    SELECT sl.ProductId,
           SUM(sl.Quantity)                AS SoldQuantity,
           SUM(sl.Quantity * sl.SalePrice) AS Revenue
    FROM SaleLine sl
    JOIN Sale sa ON sa.SaleId = sl.SaleId
    WHERE sa.StoreId = @StoreId
      AND sa.SaleDate >= @From
      AND sa.SaleDate <  @ToExclusive
    GROUP BY sl.ProductId
) s ON s.ProductId = p.ProductId
WHERE i.StoreId = @StoreId
ORDER BY ISNULL(s.SoldQuantity, 0) DESC, p.Name;";

        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@StoreId", SqlDbType.Int).Value = storeId;
        command.Parameters.Add("@From", SqlDbType.DateTime2).Value = from.Date;
        command.Parameters.Add("@ToExclusive", SqlDbType.DateTime2).Value = to.Date.AddDays(1);

        var result = new List<StockSalesOverview>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new StockSalesOverview
            {
                ProductId = reader.GetInt32(0),
                ProductName = reader.GetString(1),
                Barcode = reader.IsDBNull(2) ? "" : reader.GetString(2),
                Quantity = reader.GetInt32(3),
                MinimumStock = reader.GetInt32(4),
                SoldQuantity = reader.GetInt32(5),
                Revenue = reader.GetDecimal(6),
                PeriodDays = periodDays
            });
        }
        return result;
    }
}
