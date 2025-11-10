using System;
using System.Data.SqlClient;
using System.IO; // Для работы с файлами
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Input;

namespace Cadastral
{
    public partial class LoginWindow : Window
    {
        private DbManager _dbManager;
        private readonly string _settingsFilePath; // Путь к файлу настроек

        public LoginWindow()
        {
            InitializeComponent();
            _dbManager = new DbManager();

            // Определяем путь к файлу настроек в папке AppData
            string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string appFolderPath = Path.Combine(appDataPath, "YourAppName"); // Замените YourAppName на имя вашего приложения
            Directory.CreateDirectory(appFolderPath); // Создаем папку, если ее нет
            _settingsFilePath = Path.Combine(appFolderPath, "user.settings");

            LoadUserSettings(); // Загружаем сохраненные данные пользователя при запуске
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            ResetErrorMessages();
            if (!ValidateInput()) return;

            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password;

            if (AuthenticateUser(login, password))
            {
                SaveUserSettings(); // Сохраняем настройки, если аутентификация успешна
                MessageBox.Show("Авторизация успешна!", "Добро пожаловать", MessageBoxButton.OK, MessageBoxImage.Information);
                MainWindow mainWindow = new MainWindow();
                mainWindow.Show();
                this.Close();
            }
            else
            {
                MessageBox.Show("Неверный логин или пароль.", "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
                PasswordBox.Clear();
                LoginTextBox.Focus();
            }
        }

        private bool ValidateInput()
        {
            bool isValid = true;
            if (string.IsNullOrWhiteSpace(LoginTextBox.Text))
            {
                LoginErrorText.Visibility = Visibility.Visible;
                isValid = false;
            }
            if (string.IsNullOrWhiteSpace(PasswordBox.Password))
            {
                PasswordErrorText.Visibility = Visibility.Visible;
                isValid = false;
            }
            return isValid;
        }

        private void ResetErrorMessages()
        {
            LoginErrorText.Visibility = Visibility.Collapsed;
            PasswordErrorText.Visibility = Visibility.Collapsed;
        }

        private bool AuthenticateUser(string login, string password)
        {
            // ВАЖНО: Используйте хеширование паролей в реальном приложении!
            // string passwordHash = ComputeSha256Hash(password);
            string query = "SELECT COUNT(1) FROM Users WHERE Username = @Username AND PasswordHash = @Password";

            SqlParameter[] parameters = {
                new SqlParameter("@Username", login),
                new SqlParameter("@Password", password) // Используйте @PasswordHash с хешем в реальном приложении
            };

            try
            {
                int userCount = (int)_dbManager.ExecuteScalar(query, parameters);
                return userCount > 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Произошла ошибка при аутентификации: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        /// <summary>
        /// Сохраняет логин пользователя в локальный файл.
        /// </summary>
        private void SaveUserSettings()
        {
            try
            {
                if (RememberMeCheckBox.IsChecked == true)
                {
                    File.WriteAllText(_settingsFilePath, LoginTextBox.Text);
                }
                else
                {
                    File.WriteAllText(_settingsFilePath, string.Empty);
                }
            }
            catch (Exception ex)
            {
                // Опционально: обработать ошибку сохранения файла
                MessageBox.Show($"Не удалось сохранить настройки: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// Загружает логин пользователя из локального файла.
        /// </summary>
        private void LoadUserSettings()
        {
            try
            {
                if (File.Exists(_settingsFilePath))
                {
                    string savedUsername = File.ReadAllText(_settingsFilePath);
                    if (!string.IsNullOrEmpty(savedUsername))
                    {
                        LoginTextBox.Text = savedUsername;
                        RememberMeCheckBox.IsChecked = true;
                    }
                }
            }
            catch (Exception ex)
            {
                // Опционально: обработать ошибку чтения файла
                MessageBox.Show($"Не удалось загрузить настройки: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Border_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        static string ComputeSha256Hash(string rawData)
        {
            using (SHA256 sha256Hash = SHA256.Create())
            {
                byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(rawData));
                var builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }
    }
}