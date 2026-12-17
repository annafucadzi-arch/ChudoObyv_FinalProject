using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ChudoObyv.Models;

namespace ChudoObyv.Services
{
    /// <summary>
    /// Расчёт цены со скидкой 25% по правилу:
    /// скидка применяется к товарам, по которым НЕ было заказов
    /// в предыдущем календарном месяце относительно даты расчёта.
    /// </summary>
    public class DiscountService
    {
        private readonly ShoeStoreDbContext _db;

        public DiscountService(ShoeStoreDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Возвращает ProductId, по которым БЫЛИ заказы в предыдущем календарном месяце.
        /// На эти товары скидка НЕ распространяется.
        /// </summary>
        public HashSet<int> GetProductIdsWithSalesInPreviousMonth(DateOnly calculationDate)
        {
            var firstDayCurrentMonth = new DateOnly(calculationDate.Year, calculationDate.Month, 1);
            var firstDayPrevMonth = firstDayCurrentMonth.AddMonths(-1);

            return _db.OrderItems
                .Where(oi => oi.Order.OrderDate >= firstDayPrevMonth
                          && oi.Order.OrderDate < firstDayCurrentMonth)
                .Select(oi => oi.ProductId)
                .Distinct()
                .ToHashSet();
        }

        /// <summary>
        /// Считает цену со скидкой. Если товар продавался в прошлом месяце — без скидки.
        /// </summary>
        public decimal CalculatePrice(decimal basePrice, int productId, HashSet<int> excludedProductIds)
        {
            if (excludedProductIds.Contains(productId))
                return basePrice;

            return Math.Round(basePrice * 0.75m, 2);
        }
    }
}
