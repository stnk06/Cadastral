using Cadastral.ViewModels.Base;
using System.Data;
using LiveCharts;
using LiveCharts.Wpf;
using System;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace Cadastral.ViewModels
{
    public class AnalyticsViewModel : ViewModelBase
    {
        private readonly DbManager _dbManager;

        private string _errorMessage;
        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        private int _totalObjectsCount;
        public int TotalObjectsCount
        {
            get => _totalObjectsCount;
            set => SetProperty(ref _totalObjectsCount, value);
        }

        private decimal _averageCadastralValue;
        public decimal AverageCadastralValue
        {
            get => _averageCadastralValue;
            set => SetProperty(ref _averageCadastralValue, value);
        }

        private int _totalValuationsCount;
        public int TotalValuationsCount
        {
            get => _totalValuationsCount;
            set => SetProperty(ref _totalValuationsCount, value);
        }

        private int _regionsCount;
        public int RegionsCount
        {
            get => _regionsCount;
            set => SetProperty(ref _regionsCount, value);
        }

        private SeriesCollection _objectsByRegionSeries;
        public SeriesCollection ObjectsByRegionSeries
        {
            get => _objectsByRegionSeries;
            set => SetProperty(ref _objectsByRegionSeries, value);
        }

        private SeriesCollection _avgValueByTypeSeries;
        public SeriesCollection AvgValueByTypeSeries
        {
            get => _avgValueByTypeSeries;
            set => SetProperty(ref _avgValueByTypeSeries, value);
        }

        public string[] TypeLabels { get; set; }
        public Func<double, string> YFormatter { get; set; }

        public AnalyticsViewModel()
        {
            _dbManager = new DbManager();
            LoadAllAnalyticsData();
        }

        private void LoadAllAnalyticsData()
        {
            ErrorMessage = null;
            LoadKpiData();
            LoadObjectsByRegionChart();
            LoadAvgValueByTypeChart();
        }


        private void LoadKpiData()
        {
            try
            {
                TotalObjectsCount = Convert.ToInt32(_dbManager.ExecuteScalar("SELECT COUNT(*) FROM RealEstateObject"));
                TotalValuationsCount = Convert.ToInt32(_dbManager.ExecuteScalar("SELECT COUNT(*) FROM Valuation"));
                RegionsCount = Convert.ToInt32(_dbManager.ExecuteScalar("SELECT COUNT(*) FROM Region"));

                var avgValue = _dbManager.ExecuteScalar("SELECT AVG(CadastralValue) FROM Valuation");
                AverageCadastralValue = (avgValue == DBNull.Value) ? 0 : Convert.ToDecimal(avgValue);
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка при загрузке ключевых показателей: {ex.Message}";
            }
        }


        private void LoadObjectsByRegionChart()
        {
            ObjectsByRegionSeries = new SeriesCollection();
            string query = @"
                SELECT TOP 5 r.Name, COUNT(reo.Id) as ObjectCount 
                FROM RealEstateObject reo 
                JOIN Region r ON reo.RegionId = r.Id 
                GROUP BY r.Name 
                ORDER BY ObjectCount DESC";

            try
            {
                DataTable dt = _dbManager.GetData(query);
                if (dt != null)
                {
                    foreach (DataRow row in dt.Rows)
                    {
                        ObjectsByRegionSeries.Add(new PieSeries
                        {
                            Title = row["Name"].ToString(),
                            Values = new ChartValues<int> { Convert.ToInt32(row["ObjectCount"]) },
                            DataLabels = true
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка при загрузке графика по регионам: {ex.Message}";
            }
        }

        private void LoadAvgValueByTypeChart()
        {
            string query = @"
                SELECT ret.Name, AVG(v.CadastralValue) as AvgValue 
                FROM Valuation v 
                JOIN RealEstateObject reo ON v.ObjectId = reo.Id 
                JOIN RealEstateType ret ON reo.TypeId = ret.Id 
                GROUP BY ret.Name 
                ORDER BY AvgValue DESC";

            try
            {
                DataTable dt = _dbManager.GetData(query);
                if (dt != null && dt.Rows.Count > 0)
                {
                    var values = new ChartValues<decimal>();
                    var labels = new string[dt.Rows.Count];

                    for (int i = 0; i < dt.Rows.Count; i++)
                    {
                        values.Add(Convert.ToDecimal(dt.Rows[i]["AvgValue"]));
                        labels[i] = dt.Rows[i]["Name"].ToString();
                    }

                    TypeLabels = labels;
                    YFormatter = value => value.ToString("C", CultureInfo.GetCultureInfo("ru-RU"));

                    AvgValueByTypeSeries = new SeriesCollection
                {
                    new ColumnSeries
                    {
                        Title = "Средняя стоимость",
                        Values = values,
                        DataLabels = true,
                        LabelPoint = point => point.Y.ToString("N0")
                    }
                };
                    OnPropertyChanged(nameof(TypeLabels));
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка при загрузке графика по типам недвижимости: {ex.Message}";
            }
        }
    }
}