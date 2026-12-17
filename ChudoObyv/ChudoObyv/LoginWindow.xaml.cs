using System;
using System.Collections.Generic;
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
    /// Логика взаимодействия для LoginWindow.xaml
    /// </summary>
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            LoginTextBox.Focus();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            var login = LoginTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(login))
            {
                MessageBox.Show(
                    "Введите логин пользователя. Логин указан в списке пользователей системы (файл Users_import.xlsx).",
                    "Ошибка ввода",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                LoginTextBox.Focus();
                return;
            }

            using var db = new ShoeStoreDbContext();
            var user = db.Users
                .Include(u => u.Role)
                .FirstOrDefault(u => u.Login == login);

            if (user == null)
            {
                MessageBox.Show(
                    $"Пользователь с логином «{login}» не найден в системе.\n" +
                    "Проверьте правильность написания логина (например, asidorova) и повторите попытку.",
                    "Ошибка авторизации",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                LoginTextBox.SelectAll();
                LoginTextBox.Focus();
                return;
            }

            Session.UserId = user.Id;
            Session.Login = user.Login;
            Session.FullName = $"{user.LastName} {user.FirstName} {user.MiddleName}".Trim();
            Session.RoleName = user.Role.RoleName;

            DialogResult = true;
            Close();
        }
    }
}
