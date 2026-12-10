
namespace SevenEleven.Core.Models
{
    public class SaleLine
    {
        public int SaleLineId { get; set; }
        public int SaleId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal SalePrice { get; set; }

        public decimal CalculateLineTotal()
        {
            return Quantity * SalePrice;
        }
    }
}
