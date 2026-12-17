using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Data.SqlClient;
using System.Data;
using SevenEleven.Core.Models;

namespace SevenEleven.Core.Repositories
{
    public class ProductRepository
    {
        private readonly string _connectionString;

        public ProductRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public bool ExistsByBarcode(string barcode)
        {
            string sql =
                "SELECT COUNT (*) " +
                "FROM dbo.Product " +
                "WHERE Barcode = @Barcode;";
            using SqlConnection connection = new SqlConnection(_connectionString);
            using SqlCommand command = new SqlCommand(sql, connection);

            command.Parameters.Add("@Barcode", SqlDbType.NVarChar, 50).Value = barcode;

            connection.Open();
            int count = Convert.ToInt32(command.ExecuteScalar());

            return count > 0;
        }

        public void Add(Product product)
        {
            string sql =
                "INSERT INTO dbo.Product " +
                "(Name, Barcode, PurchasePrice, SellingPrice, ShelfLife, IsSeasonal, ProductCategoryId) " +
                "VALUES (@Name, @Barcode, @PurchasePrice, @SellingPrice, @ShelfLife, @IsSeasonal, @ProductCategoryId);";

            using SqlConnection connection = new SqlConnection(_connectionString);
            using SqlCommand command = new SqlCommand(sql, connection);

            command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = product.Name;
            command.Parameters.Add("@Barcode", SqlDbType.NVarChar, 50).Value = product.Barcode;
            command.Parameters.Add("@PurchasePrice", SqlDbType.Decimal).Value = product.PurchasePrice;
            command.Parameters.Add("@SellingPrice", SqlDbType.Decimal).Value = product.SellingPrice;
            command.Parameters.Add("@ShelfLife", SqlDbType.Int).Value = product.ShelfLife;
            command.Parameters.Add("@IsSeasonal", SqlDbType.Bit).Value = product.IsSeasonal;
            command.Parameters.Add("@ProductCategoryId", SqlDbType.Int).Value = (object?)product.ProductCategoryId ?? DBNull.Value;

            connection.Open();
            command.ExecuteNonQuery();
        }

        public List<Product> GetAllProducts()
        {
            List<Product> products = new List<Product>();

            string sql = @"
        SELECT
            p.ProductId,
            p.Name,
            p.Barcode,
            p.PurchasePrice,
            p.SellingPrice,
            p.ShelfLife,
            p.IsSeasonal,
            p.ProductCategoryId,
            COALESCE(pc.Name, 'Ingen kategori') AS CategoryName
        FROM dbo.Product p
        LEFT JOIN dbo.ProductCategory pc
            ON p.ProductCategoryId = pc.ProductCategoryId
        ORDER BY p.Name;";

            using SqlConnection connection =
                new SqlConnection(_connectionString);

            using SqlCommand command =
                new SqlCommand(sql, connection);

            connection.Open();

            using SqlDataReader reader = command.ExecuteReader();

            while (reader.Read())
            {
                Product product = new Product(
                    reader.GetInt32(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetDecimal(3),
                    reader.GetDecimal(4),
                    reader.GetInt32(5),
                    reader.GetBoolean(6),
                    reader.GetString(8),
                    reader.IsDBNull(7) ? null : reader.GetInt32(7)
                );

                products.Add(product);
            }

            return products;
        }


        public List<ProductCategory> GetCategories()
        {
            List<ProductCategory> categories = new List<ProductCategory>();

            string sql =
                "SELECT ProductCategoryId, Name " +
                "FROM dbo.ProductCategory " +
                "ORDER BY Name;";
            
            using SqlConnection connection = new SqlConnection(_connectionString);
            using SqlCommand command = new SqlCommand(sql, connection);

            connection.Open();

            using SqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                ProductCategory category = new ProductCategory
                {
                    ProductCategoryId = reader.GetInt32(0),
                    Name = reader.GetString(1)
                };

                categories.Add(category);
            }
            return categories;
        }

    }
}
