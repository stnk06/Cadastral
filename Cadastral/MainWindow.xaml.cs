using System.Windows;
using System.Windows.Controls;
using Cadastral.Pages;
using Cadastral.Views;
using System.Linq;
using Cadastral.ViewModels;

namespace Cadastral
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            if (MainMenuListBox.Items.Count > 0)
            {
                MainMenuListBox.SelectedIndex = 0;
            }
        }

        private void MainMenuListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (MainMenuListBox.SelectedItem is ListBoxItem selectedItem)
            {
                string tag = selectedItem.Tag as string;
                switch (tag)
                {
                    case "HomePage":
                        MainFrame.Navigate(new HomePage());
                        break;
                    case "TablesManagementPage":
                        MainFrame.Navigate(new TablesManagementPage());
                        break;
                    case "DictionariesManagementPage":
                        MainFrame.Navigate(new DictionariesManagementPage());
                        break;
                    case "AnalyticsPage":
                        var analyticsPage = new AnalyticsPage();
                        analyticsPage.DataContext = new AnalyticsViewModel();
                        MainFrame.Navigate(analyticsPage);
                        break;
                    case "SettingsPage":
                        MainFrame.Navigate(new SettingsPage());
                        break;
                    case "Exit":
                        MessageBoxResult result = MessageBox.Show(
                            "Вы уверены, что хотите выйти из информационной системы?",
                            "Подтверждение выхода",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Question,
                            MessageBoxResult.No // Кнопка по умолчанию - "Нет"
                        );

                        if (result == MessageBoxResult.Yes)
                        {
                            Application.Current.Shutdown();
                        }
                        else
                        {
                            if (e.RemovedItems.Count > 0 && e.RemovedItems[0] is ListBoxItem previousItem)
                            {
                                MainMenuListBox.SelectedItem = previousItem;
                            }
                            else
                            {
                                MainMenuListBox.SelectedIndex = -1;
                            }
                        }
                        break;
                    default:
                        MainFrame.Navigate(new HomePage()); // По умолчанию на главную
                        break;
                }
            }
        }
    }
}
