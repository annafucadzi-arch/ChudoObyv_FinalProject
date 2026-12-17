using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ChudoObyv.Models;

namespace ChudoObyv
{
    /// <summary>
    /// Корзина текущего пользователя (живёт в памяти в течение сессии).
    /// </summary>
    public static class Cart
    {
        public static List<CartItem> Items { get; } = new();

        public static decimal TotalAmount => Items.Sum(i => i.Total);
        public static int TotalCount => Items.Sum(i => i.Quantity);

        public static void AddOrIncrement(CartItem newItem)
        {
            var existing = Items.FirstOrDefault(i =>
                i.ProductId == newItem.ProductId && i.SizeId == newItem.SizeId);

            if (existing != null)
                existing.Quantity += newItem.Quantity;
            else
                Items.Add(newItem);
        }

        public static void Remove(CartItem item) => Items.Remove(item);
        public static void Clear() => Items.Clear();
    }
}
