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

namespace ChudoObyv
{
    /// <summary>
    /// Логика взаимодействия для CartWindow.xaml
    /// </summary>
    public partial class CartWindow : Window
    {
        public CartWindow()
        {
            InitializeComponent();
            LoadCart();
        }

        private void LoadCart()
        {
            CartListView.ItemsSource = null;
            CartListView.ItemsSource = Cart.Items.ToList();

            TotalText.Text = "Итого: " +
                Cart.TotalAmount.ToString("N2", CultureInfo.GetCultureInfo("ru-RU")) + " ₽";

            ConfirmButton.IsEnabled = Cart.Items.Count > 0;
        }

        private void RemoveSelectedButton_Click(object sender, RoutedEventArgs e)
        {
            if (CartListView.SelectedItem is not CartItem item)
            {
                MessageBox.Show(
                    "Сначала выберите позицию в списке, которую хотите удалить.",
                    "Не выбрана позиция",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            Cart.Remove(item);
            LoadCart();
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            if (Cart.Items.Count == 0)
            {
                MessageBox.Show("Корзина пуста — нечего оформлять.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var total = Cart.TotalAmount.ToString("N2", CultureInfo.GetCultureInfo("ru-RU"));
            var result = MessageBox.Show(
                $"Оформить заказ на сумму {total} ₽?\n" +
                $"Позиций: {Cart.Items.Count}, пар: {Cart.TotalCount}.\n" +
                "После подтверждения заказ будет сохранён.",
                "Подтверждение заказа",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                using var db = new ShoeStoreDbContext();

                var order = new Order
                {
                    OrderDate = DateOnly.FromDateTime(DateTime.Today),
                    ClientUserId = Session.UserId!.Value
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

                    var stock = db.StockItems.FirstOrDefault(si =>
                        si.ProductId == item.ProductId && si.SizeId == item.SizeId);
                    if (stock != null)
                        stock.Quantity -= item.Quantity;
                }

                db.SaveChanges();

                var orderId = order.Id;
                Cart.Clear();

                MessageBox.Show(
                    $"Заказ №{orderId} успешно оформлен!\n" +
                    $"Дата заказа: {DateTime.Today:dd.MM.yyyy}",
                    "Заказ оформлен", MessageBoxButton.OK, MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка при оформлении заказа: {ex.Message}\n" +
                    "Попробуйте ещё раз или обратитесь к администратору.",
                    "Ошибка оформления",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            if (Cart.Items.Count == 0)
            {
                Close();
                return;
            }

            var result = MessageBox.Show(
                "Отменить заказ и очистить корзину?\nВсе добавленные позиции будут удалены.",
                "Отмена заказа",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            Cart.Clear();
            DialogResult = false;
            Close();
        }
    }
}
