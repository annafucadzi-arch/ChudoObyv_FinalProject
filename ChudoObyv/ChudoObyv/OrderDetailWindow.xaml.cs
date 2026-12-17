using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using ChudoObyv.Models;
using Microsoft.EntityFrameworkCore;

namespace ChudoObyv
{
    /// <summary>
    /// Логика взаимодействия для OrderDetailWindow.xaml
    /// </summary>
    public partial class OrderDetailWindow : Window
    {
        private readonly int _orderId;
        private bool _isAdmin;

        public OrderDetailWindow(int orderId)
        {
            InitializeComponent();
            _orderId = orderId;
            _isAdmin = Session.IsAdmin;

            if (_isAdmin)
            {
                OrderDatePicker.IsEnabled = true;
                SaveDateButton.Visibility = Visibility.Visible;
                RemoveItemButton.Visibility = Visibility.Visible;
            }

            LoadOrder();
        }

        private void LoadOrder()
        {
            using var db = new ShoeStoreDbContext();
            var order = db.Orders
                .Include(o => o.ClientUser)
                .Include(o => o.OrderItems).ThenInclude(oi => oi.Product).ThenInclude(p => p.Manufacturer)
                .Include(o => o.OrderItems).ThenInclude(oi => oi.Size)
                .FirstOrDefault(o => o.Id == _orderId);

            if (order == null)
            {
                MessageBox.Show("Заказ не найден.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            TitleText.Text = $"Состав заказа №{order.Id}";
            ClientText.Text = $"{order.ClientUser.LastName} {order.ClientUser.FirstName} {order.ClientUser.MiddleName}".Trim();
            OrderDatePicker.SelectedDate = order.OrderDate.ToDateTime(TimeOnly.MinValue);

            var items = order.OrderItems.OrderBy(oi => oi.Id).Select(oi => new OrderItemDisplay
            {
                OrderItemId = oi.Id,
                ProductName = oi.Product.Name,
                ManufacturerName = oi.Product.Manufacturer.ManufacturerName,
                SizeValue = oi.Size.SizeValue,
                Quantity = oi.Quantity,
                UnitPrice = oi.UnitPrice
            }).ToList();

            OrderItemsListView.ItemsSource = items;

            var total = items.Sum(i => i.Total);
            TotalText.Text = "Итого: " +
                total.ToString("N2", CultureInfo.GetCultureInfo("ru-RU")) + " ₽";
        }

        private void SaveDateButton_Click(object sender, RoutedEventArgs e)
        {
            if (OrderDatePicker.SelectedDate == null)
            {
                MessageBox.Show(
                    "Выберите дату заказа.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using var db = new ShoeStoreDbContext();
                var order = db.Orders.FirstOrDefault(o => o.Id == _orderId);
                if (order == null) return;

                var newDate = DateOnly.FromDateTime(OrderDatePicker.SelectedDate.Value);
                if (order.OrderDate == newDate)
                {
                    MessageBox.Show("Дата не изменилась.",
                        "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                order.OrderDate = newDate;
                db.SaveChanges();

                MessageBox.Show("Дата заказа сохранена.",
                    "Дата изменена", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения даты: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RemoveItemButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin) return;

            if (OrderItemsListView.SelectedItem is not OrderItemDisplay item)
            {
                MessageBox.Show(
                    "Сначала выберите позицию, которую хотите удалить из заказа.",
                    "Не выбрана позиция",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
                $"Удалить позицию «{item.ProductDisplay}», размер {item.SizeDisplay}, " +
                $"кол-во {item.Quantity} из заказа №{_orderId}?\n" +
                "Остаток товара будет восстановлен.",
                "Подтверждение удаления позиции",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                using var db = new ShoeStoreDbContext();
                var orderItem = db.OrderItems
                    .Include(oi => oi.Product)
                    .FirstOrDefault(oi => oi.Id == item.OrderItemId);

                if (orderItem == null) return;

                // Восстанавливаем остаток
                var stock = db.StockItems.FirstOrDefault(si =>
                    si.ProductId == orderItem.ProductId && si.SizeId == orderItem.SizeId);
                if (stock != null)
                    stock.Quantity += orderItem.Quantity;

                db.OrderItems.Remove(orderItem);
                db.SaveChanges();

                LoadOrder();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления позиции: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e) => Close();
    }

    public class OrderItemDisplay
    {
        public int OrderItemId { get; set; }
        public string ProductName { get; set; } = "";
        public string ManufacturerName { get; set; } = "";
        public decimal SizeValue { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }

        public decimal Total => Quantity * UnitPrice;
        public string ProductDisplay => $"{ManufacturerName} | {ProductName}";
        public string SizeDisplay => SizeValue.ToString("0.#");
        public string UnitPriceDisplay =>
            UnitPrice.ToString("N2", CultureInfo.GetCultureInfo("ru-RU")) + " ₽";
        public string TotalDisplay =>
            Total.ToString("N2", CultureInfo.GetCultureInfo("ru-RU")) + " ₽";
    }
}