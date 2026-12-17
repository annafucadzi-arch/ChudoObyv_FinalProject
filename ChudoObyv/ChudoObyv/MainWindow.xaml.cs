using System.Windows;
using ChudoObyv.Models;
using ChudoObyv.Services;
using Microsoft.EntityFrameworkCore;
using System.Windows.Input;

namespace ChudoObyv
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private List<CatalogItem> _allItems = new();
        private bool _isLoaded = false;

        public MainWindow()
        {
            InitializeComponent();
            LoadCatalog();
            UpdateAuthUi();
            _isLoaded = true;
        }

        private void LoadCatalog()
        {
            using var db = new ShoeStoreDbContext();
            var discountService = new DiscountService(db);

            var calculationDate = DateOnly.FromDateTime(DateTime.Today);
            var excludedIds = discountService.GetProductIdsWithSalesInPreviousMonth(calculationDate);

            var products = db.Products
                .Include(p => p.Manufacturer)
                .Include(p => p.Subcategory).ThenInclude(sc => sc.Category)
                .Include(p => p.StockItems)
                .ToList();

            _allItems = new List<CatalogItem>();
            foreach (var p in products)
            {
                var totalQty = p.StockItems.Sum(si => si.Quantity);
                var priceWithDiscount = discountService.CalculatePrice(p.Price, p.Id, excludedIds);

                _allItems.Add(new CatalogItem
                {
                    ProductId = p.Id,
                    Name = p.Name,
                    ManufacturerName = p.Manufacturer.ManufacturerName,
                    CategoryName = p.Subcategory.Category.CategoryName,
                    Composition = p.Composition ?? string.Empty,
                    Description = p.Description ?? string.Empty,
                    Price = priceWithDiscount,
                    PriceWithoutDiscount = p.Price,
                    TotalQuantity = totalQty,
                    ImagePath = ResolveImagePath(p.ImageFileName)
                });
            }

            // Заполняем выпадающий список категорий: "Все категории" + все из БД
            var categories = _allItems
                .Select(i => i.CategoryName)
                .Distinct()
                .OrderBy(n => n)
                .ToList();
            categories.Insert(0, "Все категории");

            CategoryFilterComboBox.ItemsSource = categories;
            CategoryFilterComboBox.SelectedIndex = 0;

            ApplyFilters();
        }

        /// <summary>
        /// Применяет фильтр по категории, поиск и сортировку.
        /// Для неавторизованного — фильтры не работают, показывается весь каталог.
        /// </summary>
        private void ApplyFilters()
        {
            if (!Session.IsAuthenticated)
            {
                CatalogItems.ItemsSource = _allItems;
                return;
            }

            IEnumerable<CatalogItem> query = _allItems;

            // 1. Фильтр по категории
            if (CategoryFilterComboBox.SelectedItem is string selectedCategory
                && selectedCategory != "Все категории")
            {
                query = query.Where(i => i.CategoryName == selectedCategory);
            }

            // 2. Поиск по наименованию и описанию
            var searchText = SearchTextBox.Text?.Trim() ?? string.Empty;
            if (!string.IsNullOrEmpty(searchText))
            {
                query = query.Where(i =>
                    i.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase) ||
                    i.Description.Contains(searchText, StringComparison.OrdinalIgnoreCase));
            }

            // 3. Сортировка по цене (по отображаемой цене со скидкой)
            if (SortComboBox.SelectedIndex == 1)
                query = query.OrderBy(i => i.Price);
            else if (SortComboBox.SelectedIndex == 2)
                query = query.OrderByDescending(i => i.Price);

            CatalogItems.ItemsSource = query.ToList();
        }

        /// <summary>
        /// Обработчик изменения любого из фильтров — работает в реальном времени.
        /// </summary>
        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isLoaded) return;
            ApplyFilters();
        }

        private void UpdateAuthUi()
        {
            FilterPanel.Visibility = Session.IsAuthenticated ? Visibility.Visible : Visibility.Collapsed;
            CartButton.Visibility = Session.IsAuthenticated ? Visibility.Visible : Visibility.Collapsed;
            OrdersButton.Visibility = Session.IsManagerOrAdmin ? Visibility.Visible : Visibility.Collapsed;

            if (Session.IsAuthenticated)
            {
                UserFullNameText.Text = Session.FullName;
                UserFullNameText.Visibility = Visibility.Visible;
                LoginLogoutButton.Content = "Выйти";
            }
            else
            {
                UserFullNameText.Visibility = Visibility.Collapsed;
                LoginLogoutButton.Content = "Войти";
            }
        }

        private void LoginLogoutButton_Click(object sender, RoutedEventArgs e)
        {
            if (Session.IsAuthenticated)
            {
                var result = MessageBox.Show(
                    "Вы действительно хотите выйти из учётной записи?",
                    "Подтверждение выхода",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes) return;

                Session.Clear();
                ResetFilters();
                UpdateAuthUi();
                ApplyFilters();
            }
            else
            {
                var loginWindow = new LoginWindow { Owner = this };
                if (loginWindow.ShowDialog() == true)
                {
                    UpdateAuthUi();
                    ApplyFilters();
                }
            }
        }

        private void ResetFilters()
        {
            SearchTextBox.Text = string.Empty;

            if (CategoryFilterComboBox.Items.Count > 0)
                CategoryFilterComboBox.SelectedIndex = 0;

            SortComboBox.SelectedIndex = 0;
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

        private void CartButton_Click(object sender, RoutedEventArgs e)
        {
            OpenCart();
        }

        private void CatalogCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (!Session.IsAuthenticated)
            {
                MessageBox.Show(
                    "Для просмотра товара и оформления заказа необходимо войти в систему.\n" +
                    "Нажмите кнопку «Войти» в правом верхнем углу и введите логин.",
                    "Требуется авторизация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (sender is FrameworkElement fe && fe.DataContext is CatalogItem item)
            {
                var productWindow = new ProductWindow(item.ProductId, item.Price) { Owner = this };
                if (productWindow.ShowDialog() == true)
                {
                    var count = Cart.TotalCount;
                    var answer = MessageBox.Show(
                        $"В корзине {count} пар. Перейти к оформлению заказа?",
                        "Товар добавлен",
                        MessageBoxButton.YesNo, MessageBoxImage.Question);

                    if (answer == MessageBoxResult.Yes)
                        OpenCart();
                }
            }
        }

        private void OpenCart()
        {
            var cartWindow = new CartWindow { Owner = this };
            if (cartWindow.ShowDialog() == true)
            {
                // Заказ оформлен → обновить остатки и каталог
                LoadCatalog();
                UpdateAuthUi();
            }
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            var w = new OrdersWindow { Owner = this };
            w.ShowDialog();

            // после управления заказами — остатки могли поменяться, каталог пересчитываем
            LoadCatalog();
            ApplyFilters();
        }
    }
}