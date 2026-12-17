using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChudoObyv.Models
{
    public class CartItem
    {
        public int ProductId { get; set; }
        public int SizeId { get; set; }
        public string ProductName { get; set; } = "";
        public string ManufacturerName { get; set; } = "";
        public decimal SizeValue { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }

        public decimal Total => Quantity * UnitPrice;

        public string SizeDisplay => SizeValue.ToString("0.#");
        public string UnitPriceDisplay => UnitPrice.ToString("N2", CultureInfo.GetCultureInfo("ru-RU")) + " ₽";
        public string TotalDisplay => Total.ToString("N2", CultureInfo.GetCultureInfo("ru-RU")) + " ₽";
        public string ProductDisplay => $"{ManufacturerName} | {ProductName}";
    }
}
