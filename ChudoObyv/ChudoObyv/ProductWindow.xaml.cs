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
    /// Логика взаимодействия для ProductWindow.xaml
    /// </summary>
    public partial class ProductWindow : Window
    {
        private readonly int _productId;
        private readonly decimal _priceWithDiscount;
        private Product? _product;
        private List<StockItem> _availableStock = new();

        public ProductWindow(int productId, decimal priceWithDiscount)
        {
            InitializeComponent();
            _productId = productId;
            _priceWithDiscount = priceWithDiscount;
            LoadProduct();
        }

        private void LoadProduct()
        {
            using var db = new ShoeStoreDbContext();
            _product = db.Products
                .Include(p => p.Manufacturer)
                .Include(p => p.Subcategory).ThenInclude(sc => sc.Category)
                .Include(p => p.StockItems).ThenInclude(si => si.Size)
                .FirstOrDefault(p => p.Id == _productId);

            if (_product == null)
            {
                MessageBox.Show(
                    "Товар не найден в базе данных.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            var imagePath = ResolveImagePath(_product.ImageFileName);
            ProductImage.Source = new System.Windows.Media.Imaging.BitmapImage(new Uri(imagePath, UriKind.Relative));

            ManufacturerText.Text = _product.Manufacturer.ManufacturerName;
            NameText.Text = _product.Name;
            CategoryText.Text = _product.Subcategory.Category.CategoryName;
            PriceText.Text = _priceWithDiscount.ToString("N2", CultureInfo.GetCultureInfo("ru-RU")) + " ₽";
            CompositionText.Text = _product.Composition ?? "—";
            DescriptionText.Text = _product.Description ?? "—";

            // Только размеры, которые есть в наличии
            _availableStock = _product.StockItems
                .Where(si => si.Quantity > 0)
                .OrderBy(si => si.Size.SizeValue)
                .ToList();

            if (_availableStock.Count == 0)
            {
                SizeRangeText.Text = "нет в наличии";
                SizesComboBox.IsEnabled = false;
                QuantityTextBox.IsEnabled = false;
                AddToCartButton.IsEnabled = false;

                MessageBox.Show(
                    "Для этого товара нет доступных для заказа размеров.",
                    "Товар недоступен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else
            {
                var min = _availableStock.First().Size.SizeValue;
                var max = _availableStock.Last().Size.SizeValue;
                SizeRangeText.Text = min == max
                    ? min.ToString("0.#")
                    : $"{min:0.#} — {max:0.#}";

                SizesComboBox.ItemsSource = _availableStock
                    .Select(si => si.Size.SizeValue)
                    .ToList();
                SizesComboBox.SelectedIndex = 0;
            }
        }

        private void AddToCartButton_Click(object sender, RoutedEventArgs e)
        {
            if (SizesComboBox.SelectedItem == null)
            {
                MessageBox.Show(
                    "Выберите размер перед добавлением в заказ.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(QuantityTextBox.Text.Trim(), out int qty) || qty <= 0)
            {
                MessageBox.Show(
                    "Введите корректное количество — целое число больше нуля (например, 1 или 2).",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                QuantityTextBox.Focus();
                QuantityTextBox.SelectAll();
                return;
            }

            var selectedSizeValue = (decimal)SizesComboBox.SelectedItem;
            var stockItem = _availableStock.First(si => si.Size.SizeValue == selectedSizeValue);

            if (qty > stockItem.Quantity)
            {
                MessageBox.Show(
                    $"Для размера {selectedSizeValue:0.#} доступно только {stockItem.Quantity} пар.\n" +
                    "Уменьшите количество и повторите попытку.",
                    "Недостаточно товара", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Учитываем уже добавленное в корзину
            var existingInCart = Cart.Items.FirstOrDefault(i =>
                i.ProductId == _productId && i.SizeId == stockItem.SizeId);
            var alreadyInCart = existingInCart?.Quantity ?? 0;

            if (alreadyInCart + qty > stockItem.Quantity)
            {
                var left = stockItem.Quantity - alreadyInCart;
                MessageBox.Show(
                    $"В корзине уже {alreadyInCart} пар этого размера.\n" +
                    $"Доступно для добавления ещё: {left} пар.",
                    "Ограничение количества", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Cart.AddOrIncrement(new CartItem
            {
                ProductId = _productId,
                SizeId = stockItem.SizeId,
                ProductName = _product!.Name,
                ManufacturerName = _product.Manufacturer.ManufacturerName,
                SizeValue = selectedSizeValue,
                Quantity = qty,
                UnitPrice = _priceWithDiscount
            });

            MessageBox.Show(
                $"Товар добавлен в заказ:\n" +
                $"{_product.Name}, размер {selectedSizeValue:0.#}, {qty} шт.",
                "Товар добавлен", MessageBoxButton.OK, MessageBoxImage.Information);

            DialogResult = true;
            Close();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private string ResolveImagePath(string? imageFileName)
        {
            if (string.IsNullOrWhiteSpace(imageFileName))
                return "/Resources/picture.png";

            var resourcePath = $"/Resources/Products/{imageFileName}";
            var uri = new Uri(resourcePath, UriKind.Relative);

            var streamInfo = Application.GetResourceStream(uri);
            return streamInfo != null ? resourcePath : "/Resources/picture.png";
        }
    }
}
