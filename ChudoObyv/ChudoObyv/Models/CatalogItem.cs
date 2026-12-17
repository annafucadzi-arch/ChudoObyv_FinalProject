using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;

namespace ChudoObyv.Models
{
    /// <summary>
    /// Элемент каталога для отображения на главной форме.
    /// </summary>
    public class CatalogItem
    {
        public int ProductId { get; set; }
        public string Name { get; set; } = "";
        public string ManufacturerName { get; set; } = "";
        public string CategoryName { get; set; } = "";
        public string Composition { get; set; } = "";
        public string Description { get; set; } = "";   // для поиска

        public decimal Price { get; set; }
        public decimal PriceWithoutDiscount { get; set; }
        public int TotalQuantity { get; set; }
        public string ImagePath { get; set; } = "/Resources/picture.png";

        public string HeaderDisplay => $"{ManufacturerName} | {Name}";
        public string QuantityText => TotalQuantity > 5 ? "много" : "мало";
        public string QuantityDisplay => $"Количество: {QuantityText} ({TotalQuantity} пар)";

        public string PriceDisplay =>
            Price.ToString("N2", CultureInfo.GetCultureInfo("ru-RU")) + " ₽";

        public Brush RowBackground => TotalQuantity <= 3
            ? new SolidColorBrush(Color.FromRgb(0xFF, 0x80, 0x80))
            : Brushes.Transparent;
    }
}
