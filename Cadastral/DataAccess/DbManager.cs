using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Configuration;

namespace Cadastral
{
    public class DbManager
    {
        private readonly string _connectionString;

        public DbManager()
        {
            try
            {
                _connectionString = ConfigurationManager.ConnectionStrings["CadastralDb"].ConnectionString;
                if (string.IsNullOrEmpty(_connectionString))
                {
                    throw new Exception("Строка подключения 'CadastralDb' не найдена или пуста в App.config.");
                }
            }
            catch (Exception ex)
            {

                MessageBox.Show($"Критическая ошибка при чтении конфигурации (App.config).\n\nСистемная информация: {ex.Message}",
                                "Ошибка конфигурации", MessageBoxButton.OK, MessageBoxImage.Error);
                _connectionString = null;
                return;
            }

            try
            {
                using (SqlConnection connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось подключиться к базе данных. Проверьте строку подключения в App.config и доступность сервера.\n\nСистемная информация: {ex.Message}",
                                "Критическая ошибка подключения", MessageBoxButton.OK, MessageBoxImage.Error);
                _connectionString = null;
            }
        }

        public DataTable GetData(string query, params SqlParameter[] parameters)
        {
            if (string.IsNullOrEmpty(_connectionString))
            {
                throw new InvalidOperationException("Отсутствует подключение к базе данных (ошибка инициализации).");
            }

            DataTable dataTable = new DataTable();
            try
            {
                using (SqlConnection connection = new SqlConnection(_connectionString))
                {
                    SqlCommand command = new SqlCommand(query, connection);
                    if (parameters != null)
                    {
                        command.Parameters.AddRange(parameters);
                    }
                    SqlDataAdapter adapter = new SqlDataAdapter(command);
                    connection.Open();
                    adapter.Fill(dataTable);
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка при получении данных: {ex.Message}\n\nSQL: {query}", ex);
            }
            return dataTable;
        }

        public int ExecuteNonQuery(string query, params SqlParameter[] parameters)
        {
            if (string.IsNullOrEmpty(_connectionString))
            {
                throw new InvalidOperationException("Отсутствует подключение к базе данных (ошибка инициализации).");
            }
            try
            {
                using (SqlConnection connection = new SqlConnection(_connectionString))
                {
                    SqlCommand command = new SqlCommand(query, connection);
                    if (parameters != null)
                    {
                        command.Parameters.AddRange(parameters);
                    }
                    connection.Open();
                    return command.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка при выполнении операции: {ex.Message}\n\nSQL: {query}", ex);
            }
        }

        public object ExecuteScalar(string query, params SqlParameter[] parameters)
        {
            if (string.IsNullOrEmpty(_connectionString))
            {
                throw new InvalidOperationException("Отсутствует подключение к базе данных (ошибка инициализации).");
            }
            try
            {
                using (SqlConnection connection = new SqlConnection(_connectionString))
                {
                    SqlCommand command = new SqlCommand(query, connection);
                    if (parameters != null)
                    {
                        command.Parameters.AddRange(parameters);
                    }
                    connection.Open();
                    return command.ExecuteScalar();
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка при выполнении скалярного запроса: {ex.Message}\n\nSQL: {query}", ex);
            }
        }
    }
}