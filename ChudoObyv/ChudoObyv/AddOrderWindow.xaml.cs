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
using ChudoObyv.Services;
using Microsoft.EntityFrameworkCore;

namespace ChudoObyv
{
    /// <summary>
    /// Логика взаимодействия для AddOrderWindow.xaml
    /// </summary>
    public partial class AddOrderWindow : Window
    {
        private List<ProductForOrder> _allProducts = new();

        public AddOrderWindow()
        {
            InitializeComponent();
            Cart.Clear();  // начинаем с чистой корзины для нового заказа
            LoadClients();
            LoadProducts();
            OrderDatePicker.SelectedDate = DateTime.Today;
            UpdateCartSummary();
        }

        private void LoadClients()
        {
            using var db = new ShoeStoreDbContext();
            var clients = db.Users
                .OrderBy(u => u.LastName)
                .ThenBy(u => u.FirstName)
                .ToList()
                .Select(u => new ClientOption
                {
                    Id = u.Id,
                    Display = $"{u.LastName} {u.FirstName} {u.MiddleName}".Trim() + $" (логин: {u.Login})"
                }).ToList();

            ClientComboBox.ItemsSource = clients;
            ClientComboBox.SelectedIndex = 0;
        }

        private void LoadProducts()
        {
            using var db = new ShoeStoreDbContext();
            var discountService = new DiscountService(db);
            var calcDate = DateOnly.FromDateTime(DateTime.Today);
            var excluded = discountService.GetProductIdsWithSalesInPreviousMonth(calcDate);

            var products = db.Products
                .Include(p => p.Manufacturer)
                .Include(p => p.StockItems)
                .ToList();

            _allProducts = products.Select(p => new ProductForOrder
            {
                Id = p.Id,
                Name = p.Name,
                ManufacturerName = p.Manufacturer.ManufacturerName,
                Price = discountService.CalculatePrice(p.Price, p.Id, excluded),
                TotalQuantity = p.StockItems.Sum(si => si.Quantity)
            }).ToList();

            FilterProducts();
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            FilterProducts();
        }

        private void FilterProducts()
        {
            var query = _allProducts.AsEnumerable();
            var text = SearchTextBox.Text?.Trim() ?? string.Empty;
            if (!string.IsNullOrEmpty(text))
            {
                query = query.Where(p =>
                    p.Name.Contains(text, StringComparison.OrdinalIgnoreCase));
            }
            ProductsListView.ItemsSource = query.ToList();
        }

        private void AddSelectedProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsListView.SelectedItem is not ProductForOrder selected)
            {
                MessageBox.Show(
                    "Выберите товар в списке, который хотите добавить в заказ.",
                    "Не выбран товар",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // Переиспользуем ProductWindow — он добавит товар в Cart
            var pw = new ProductWindow(selected.Id, selected.Price) { Owner = this };
            if (pw.ShowDialog() == true)
            {
                UpdateCartSummary();
            }
        }

        private void UpdateCartSummary()
        {
            CartSummaryText.Text =
                $"В корзине: {Cart.TotalCount} пар, {Cart.Items.Count} позиций, " +
                $"итого: {Cart.TotalAmount.ToString("N2", CultureInfo.GetCultureInfo("ru-RU"))} ₽";
        }

        private void ClearCartButton_Click(object sender, RoutedEventArgs e)
        {
            if (Cart.Items.Count == 0) return;

            var r = MessageBox.Show(
                "Очистить корзину?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (r == MessageBoxResult.Yes)
            {
                Cart.Clear();
                UpdateCartSummary();
            }
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            if (ClientComboBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите клиента.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (OrderDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату заказа.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (Cart.Items.Count == 0)
            {
                MessageBox.Show(
                    "В корзине нет ни одной позиции — нечего оформлять.",
                    "Пустой заказ",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var clientId = (int)ClientComboBox.SelectedValue;
            var date = DateOnly.FromDateTime(OrderDatePicker.SelectedDate.Value);

            try
            {
                using var db = new ShoeStoreDbContext();

                // Проверка остатков и списание
                foreach (var item in Cart.Items)
                {
                    var stock = db.StockItems.FirstOrDefault(si =>
                        si.ProductId == item.ProductId && si.SizeId == item.SizeId);
                    if (stock == null || stock.Quantity < item.Quantity)
                    {
                        MessageBox.Show(
                            $"Недостаточно товара «{item.ProductName}», размер {item.SizeDisplay}.\n" +
                            $"Доступно: {stock?.Quantity ?? 0}, требуется: {item.Quantity}.",
                            "Недостаточно товара",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }

                var order = new Order
                {
                    OrderDate = date,
                    ClientUserId = clientId
                };
                db.Orders.Add(order);
                db.SaveChanges();

                foreach (var item in Cart.Items)
                {
                    db.OrderItems.Add(new OrderItem
                    {
                        OrderId = order.Id,
                        ProductId = item.ProductId,
                        SizeId = item.SizeId,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice
                    });

                    var stock = db.StockItems.First(si =>
                        si.ProductId == item.ProductId && si.SizeId == item.SizeId);
                    stock.Quantity -= item.Quantity;
                }

                db.SaveChanges();

                var orderId = order.Id;
                Cart.Clear();

                MessageBox.Show(
                    $"Заказ №{orderId} успешно создан.\n" +
                    $"Дата: {date:dd.MM.yyyy}",
                    "Заказ создан", MessageBoxButton.OK, MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания заказа: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Cart.Clear();
            Close();
        }
    }

    public class ClientOption
    {
        public int Id { get; set; }
        public string Display { get; set; } = "";
    }

    public class ProductForOrder
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string ManufacturerName { get; set; } = "";
        public decimal Price { get; set; }
        public int TotalQuantity { get; set; }

        public string PriceDisplay =>
            Price.ToString("N2", CultureInfo.GetCultureInfo("ru-RU")) + " ₽";
    }
}
