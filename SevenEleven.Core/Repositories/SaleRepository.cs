
using Microsoft.Data.SqlClient;
using SevenEleven.Core.Models;

namespace SevenEleven.Core.Repositories
{
    public class SaleRepository
    {
        private readonly string _connectionString;

        public SaleRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public int RegisterSale(Sale sale)
        {
            if (sale == null)
                throw new ArgumentNullException(nameof(sale));

            if (sale.StoreId <= 0)
                throw new ArgumentException("Ugyldig butik.");

            if (sale.SaleLines == null || sale.SaleLines.Count == 0)
                throw new InvalidOperationException(
                    "Salget skal indeholde mindst ét produkt.");

            using SqlConnection connection =
                new SqlConnection(_connectionString);

            connection.Open();

            using SqlTransaction transaction =
                connection.BeginTransaction();

            try
            {
                // Create sale
                string saleSql = @"
                    INSERT INTO Sale (StoreId)
                    OUTPUT INSERTED.SaleId
                    VALUES (@StoreId)";

                using SqlCommand saleCommand =
                    new SqlCommand(saleSql, connection, transaction);

                saleCommand.Parameters.AddWithValue(
                    "@StoreId", sale.StoreId);

                int saleId = (int)saleCommand.ExecuteScalar()!;

                foreach (SaleLine line in sale.SaleLines)
                {
                    if (line.ProductId <= 0 || line.Quantity <= 0)
                        throw new InvalidOperationException(
                            "Produkt og antal skal være gyldige.");

                    // Reduce inventory
                    string inventorySql = @"
                        UPDATE Inventory
                        SET Quantity = Quantity - @Quantity,
                            LastUpdated = SYSDATETIME()
                        WHERE ProductId = @ProductId
                          AND StoreId = @StoreId
                          AND Quantity >= @Quantity";

                    using SqlCommand inventoryCommand =
                        new SqlCommand(
                            inventorySql, connection, transaction);

                    inventoryCommand.Parameters.AddWithValue(
                        "@Quantity", line.Quantity);
                    inventoryCommand.Parameters.AddWithValue(
                        "@ProductId", line.ProductId);
                    inventoryCommand.Parameters.AddWithValue(
                        "@StoreId", sale.StoreId);

                    int affectedRows =
                        inventoryCommand.ExecuteNonQuery();

                    if (affectedRows != 1)
                        throw new InvalidOperationException(
                            "Produktet findes ikke på lager, " +
                            "eller der er ikke nok varer.");

                    // Save sale line using current product price
                    string lineSql = @"
                        INSERT INTO SaleLine
                            (SaleId, ProductId, Quantity, SalePrice)
                        SELECT
                            @SaleId, ProductId, @Quantity, SellingPrice
                        FROM Product
                        WHERE ProductId = @ProductId
                          AND SellingPrice IS NOT NULL";

                    using SqlCommand lineCommand =
                        new SqlCommand(lineSql, connection, transaction);

                    lineCommand.Parameters.AddWithValue(
                        "@SaleId", saleId);
                    lineCommand.Parameters.AddWithValue(
                        "@ProductId", line.ProductId);
                    lineCommand.Parameters.AddWithValue(
                        "@Quantity", line.Quantity);

                    if (lineCommand.ExecuteNonQuery() != 1)
                        throw new InvalidOperationException(
                            "Produktet mangler en gyldig salgspris.");
                }

                transaction.Commit();

                sale.SaleId = saleId;
                return saleId;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
    }
}
