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
    /// Логика взаимодействия для OrdersWindow.xaml
    /// </summary>
    public partial class OrdersWindow : Window
    {
        public OrdersWindow()
        {
            InitializeComponent();
            LoadOrders();
        }

        private void LoadOrders()
        {
            using var db = new ShoeStoreDbContext();
            var orders = db.Orders
                .Include(o => o.ClientUser)
                .Include(o => o.OrderItems)
                .OrderBy(o => o.Id)
                .ToList();

            var items = orders.Select(o => new OrderListItem
            {
                Id = o.Id,
                OrderDate = o.OrderDate,
                ClientFullName = $"{o.ClientUser.LastName} {o.ClientUser.FirstName} {o.ClientUser.MiddleName}".Trim(),
                ItemsCount = o.OrderItems.Count,
                Total = o.OrderItems.Sum(oi => oi.Quantity * oi.UnitPrice)
            }).ToList();

            OrdersListView.ItemsSource = items;
        }

        private void AddOrderButton_Click(object sender, RoutedEventArgs e)
        {
            var addWindow = new AddOrderWindow { Owner = this };
            if (addWindow.ShowDialog() == true)
                LoadOrders();
        }

        private void DeleteOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersListView.SelectedItem is not OrderListItem item)
            {
                MessageBox.Show(
                    "Сначала выберите заказ в списке, который хотите удалить.",
                    "Не выбран заказ",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
                $"Удалить заказ №{item.Id} от {item.OrderDate:dd.MM.yyyy}?\n" +
                $"Клиент: {item.ClientFullName}.\n" +
                "Все позиции заказа будут удалены, остатки товара будут восстановлены.",
                "Подтверждение удаления",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                using var db = new ShoeStoreDbContext();
                var order = db.Orders
                    .Include(o => o.OrderItems)
                    .FirstOrDefault(o => o.Id == item.Id);

                if (order == null) return;

                // Восстанавливаем остатки по каждой позиции
                foreach (var oi in order.OrderItems)
                {
                    var stock = db.StockItems.FirstOrDefault(si =>
                        si.ProductId == oi.ProductId && si.SizeId == oi.SizeId);
                    if (stock != null)
                        stock.Quantity += oi.Quantity;
                }

                db.Orders.Remove(order);
                db.SaveChanges();

                MessageBox.Show($"Заказ №{item.Id} удалён, остатки восстановлены.",
                    "Заказ удалён", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadOrders();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления заказа: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersListView.SelectedItem is not OrderListItem item)
            {
                MessageBox.Show(
                    "Сначала выберите заказ в списке, состав которого хотите просмотреть.",
                    "Не выбран заказ",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var detailWindow = new OrderDetailWindow(item.Id) { Owner = this };
            detailWindow.ShowDialog();
            LoadOrders();   // обновить, если внутри что-то поменяли
        }

        private void BackButton_Click(object sender, RoutedEventArgs e) => Close();
    }

    /// <summary>
    /// Строка списка заказов для отображения в OrdersWindow.
    /// </summary>
    public class OrderListItem
    {
        public int Id { get; set; }
        public DateOnly OrderDate { get; set; }
        public string ClientFullName { get; set; } = "";
        public int ItemsCount { get; set; }
        public decimal Total { get; set; }

        public string OrderDateDisplay => OrderDate.ToString("dd.MM.yyyy");
        public string TotalDisplay =>
            Total.ToString("N2", CultureInfo.GetCultureInfo("ru-RU")) + " ₽";
    }
}
