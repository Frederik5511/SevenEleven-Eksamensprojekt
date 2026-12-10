
namespace SevenEleven.Core.Models
{
    public class Sale
    {
        public int SaleId { get; set; }
        public int StoreId { get; set; }
        public DateTime SaleDate { get; set; }

        public List<SaleLine> SaleLines { get; set; } = new();

        public decimal CalculateTotal()
        {
            return SaleLines.Sum(line =>
                line.CalculateLineTotal());
        }
    }
}
