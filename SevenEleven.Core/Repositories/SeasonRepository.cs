using Microsoft.Data.SqlClient;
using SevenEleven.Core.Models;

namespace SevenEleven.Core.Repositories;

public class SeasonRepository(string connectionString)
{
    public List<SeasonProductOverview> GetSeasonProducts()
    {
        using var connection = new SqlConnection(connectionString);
        connection.Open();

        var periods = new List<SeasonPeriod>();
        using (var periodCommand = new SqlCommand("SELECT SeasonPeriodId, ProductId, StartDate, EndDate FROM SeasonPeriod ORDER BY StartDate", connection))
        using (var reader = periodCommand.ExecuteReader())
        {
            while (reader.Read())
                periods.Add(new SeasonPeriod { SeasonPeriodId = reader.GetInt32(0), ProductId = reader.GetInt32(1), StartDate = reader.GetDateTime(2), EndDate = reader.GetDateTime(3) });
        }

        var products = new List<SeasonProductOverview>();
        using (var productCommand = new SqlCommand("SELECT ProductId, Name, Barcode, IsSeasonal FROM Product ORDER BY Name", connection))
        using (var reader = productCommand.ExecuteReader())
        {
            while (reader.Read())
            {
                var productId = reader.GetInt32(0);
                products.Add(new SeasonProductOverview
                {
                    ProductId = productId,
                    ProductName = reader.GetString(1),
                    Barcode = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    IsSeasonal = !reader.IsDBNull(3) && reader.GetBoolean(3),
                    SeasonPeriods = periods.Where(p => p.ProductId == productId).ToList()
                });
            }
        }
        return products;
    }

    public int AddSeasonPeriod(int productId, DateTime startDate, DateTime endDate)
    {
        if (endDate.Date < startDate.Date) throw new InvalidOperationException("Slutdatoen skal være samme dag eller efter startdatoen.");
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            using (var overlapCheck = new SqlCommand(@"SELECT COUNT(1) FROM SeasonPeriod
WHERE ProductId = @ProductId AND StartDate <= @EndDate AND @StartDate <= EndDate", connection, transaction))
            {
                overlapCheck.Parameters.AddWithValue("@ProductId", productId);
                overlapCheck.Parameters.AddWithValue("@StartDate", startDate.Date);
                overlapCheck.Parameters.AddWithValue("@EndDate", endDate.Date);
                if ((int)overlapCheck.ExecuteScalar()! > 0)
                    throw new InvalidOperationException("Perioden overlapper med en sæson, der allerede er registreret for varen.");
            }

            using var insertCommand = new SqlCommand(@"INSERT INTO SeasonPeriod(ProductId, StartDate, EndDate)
OUTPUT INSERTED.SeasonPeriodId VALUES (@ProductId, @StartDate, @EndDate)", connection, transaction);
            insertCommand.Parameters.AddWithValue("@ProductId", productId);
            insertCommand.Parameters.AddWithValue("@StartDate", startDate.Date);
            insertCommand.Parameters.AddWithValue("@EndDate", endDate.Date);
            var seasonPeriodId = (int)insertCommand.ExecuteScalar()!;

            using var updateCommand = new SqlCommand("UPDATE Product SET IsSeasonal = 1 WHERE ProductId = @ProductId", connection, transaction);
            updateCommand.Parameters.AddWithValue("@ProductId", productId);
            updateCommand.ExecuteNonQuery();

            transaction.Commit();
            return seasonPeriodId;
        }
        catch { transaction.Rollback(); throw; }
    }

    public void DeleteSeasonPeriod(int seasonPeriodId)
    {
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var command = new SqlCommand("DELETE FROM SeasonPeriod WHERE SeasonPeriodId = @SeasonPeriodId", connection);
        command.Parameters.AddWithValue("@SeasonPeriodId", seasonPeriodId);
        command.ExecuteNonQuery();
    }

    public void SetSeasonal(int productId, bool isSeasonal)
    {
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var command = new SqlCommand("UPDATE Product SET IsSeasonal = @IsSeasonal WHERE ProductId = @ProductId", connection);
        command.Parameters.AddWithValue("@IsSeasonal", isSeasonal);
        command.Parameters.AddWithValue("@ProductId", productId);
        command.ExecuteNonQuery();
    }
}
