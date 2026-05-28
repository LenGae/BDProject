using System;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using LiveCharts;
using LiveCharts.Wpf;
using System.Windows.Shapes;
using System.Windows.Media;
using System.Globalization;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using NTSPoint = NetTopologySuite.Geometries.Point;
using WpfPoint = System.Windows.Point;
using Point = System.Windows.Point;
using NTSPolygon = NetTopologySuite.Geometries.Polygon;
using WpfPolygon = System.Windows.Shapes.Polygon;



namespace WpfApp1
{

    public static class Extensions
    {
        public static double Median(this IEnumerable<double> source)
        {
            var sorted = source.OrderBy(x => x).ToArray();
            int n = sorted.Length;

            return n % 2 == 0
                ? (sorted[n / 2 - 1] + sorted[n / 2]) / 2.0
                : sorted[n / 2];
        }
    }

    public partial class MainWindow : Window
    {
        private string connectionString = @"Server=DBSRV\AG2025;Database=""LeymanSE2307g1 Project"";Trusted_Connection=True;TrustServerCertificate=True;";
        private string currentTable = "Measurements";
        private DataTable currentDataTable = new DataTable();
        private string currentFilter = "";
        private string currentSiteId = "";

        private ChartValues<double> measurementValues = new ChartValues<double>();
        private ChartValues<double> syntheticValues = new ChartValues<double>();
        private List<string> stationLabels = new List<string>();

        private Dictionary<string, string> tabToTable = new Dictionary<string, string>
        {
            { "Проекты", "Projects" },
            { "Участки", "Sites" },
            { "Профили", "Profiles" },
            { "Пикеты", "Stations" },
            { "Измерения", "Measurements" },
            { "Синтетические данные", "SyntheticData" },
            { "Оборудование", "Equipment" },
            { "Пользователи", "Users" },
            { "Отчёты", "Reports" }
        };

        public class Station
        {
            public double Latitude { get; set; }
            public double Longitude { get; set; }
        }

        public MainWindow()
        {
            InitializeComponent();
            LoadTable("Measurements");            LoadProjectsToComboBox();
            InitializeChart();
            LoadNavigationTree();

            if (NavigationTree != null)
            {
                NavigationTree.SelectedItemChanged += NavigationTree_SelectedItemChanged;
            }
        }
        private void LoadProjectsToComboBox()
        {
            try
            {
                using SqlConnection conn = new SqlConnection(connectionString);
                conn.Open();

                SqlDataAdapter adapter = new SqlDataAdapter(
                    "SELECT ProjectID, ProjectName FROM Projects", conn);

                DataTable dt = new DataTable();
                adapter.Fill(dt);

                if (ProjectComboBox != null)
                {
                    ProjectComboBox.ItemsSource = dt.DefaultView;
                    ProjectComboBox.DisplayMemberPath = "ProjectName";
                    ProjectComboBox.SelectedValuePath = "ProjectID";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки списка проектов: {ex.Message}");
            }
        }

        private void ProjectComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (ProjectComboBox.SelectedValue != null)
                {
                    int projectId = Convert.ToInt32(ProjectComboBox.SelectedValue);

                    using SqlConnection conn = new SqlConnection(connectionString);
                    conn.Open();

                    string query = $"SELECT * FROM Sites WHERE ProjectID = {projectId}";
                    SqlDataAdapter adapter = new SqlDataAdapter(query, conn);

                    currentDataTable = new DataTable();
                    adapter.Fill(currentDataTable);

                    MainGrid.ItemsSource = currentDataTable.DefaultView;
                    currentTable = "Sites";

                    UpdateStatus($"Выбран проект ID = {projectId}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка выбора проекта: {ex.Message}");
            }
        }

        private void LoadNavigationTree()
        {
            try
            {
                using SqlConnection conn = new SqlConnection(connectionString);
                conn.Open();

                NavigationTree.Items.Clear();

                SqlCommand cmd = new SqlCommand("SELECT ProjectID, ProjectName FROM Projects", conn);
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    int projectId = reader.GetInt32(0);
                    string projectName = reader.GetString(1);

                    var projectItem = new TreeViewItem
                    {
                        Header = $"Проект \"{projectName}\"",
                        Tag = $"Project_{projectId}",
                        IsExpanded = true
                    };

                    using (SqlConnection conn2 = new SqlConnection(connectionString))
                    {
                        conn2.Open();
                        SqlCommand cmd2 = new SqlCommand("SELECT SiteID, SiteName FROM Sites WHERE ProjectID = @ProjectID", conn2);
                        cmd2.Parameters.AddWithValue("@ProjectID", projectId);
                        SqlDataReader reader2 = cmd2.ExecuteReader();

                        while (reader2.Read())
                        {
                            int siteId = reader2.GetInt32(0);
                            string siteName = reader2.GetString(1);

                            var siteItem = new TreeViewItem
                            {
                                Header = $"Участок \"{siteName}\"",
                                Tag = $"Site_{siteId}",
                                IsExpanded = true
                            };

                            using (SqlConnection conn3 = new SqlConnection(connectionString))
                            {
                                conn3.Open();
                                SqlCommand cmd3 = new SqlCommand("SELECT ProfileID, ProfileNumber FROM Profiles WHERE SiteID = @SiteID", conn3);
                                cmd3.Parameters.AddWithValue("@SiteID", siteId);
                                SqlDataReader reader3 = cmd3.ExecuteReader();

                                while (reader3.Read())
                                {
                                    int profileId = reader3.GetInt32(0);
                                    string profileNumber = reader3.GetString(1);

                                    var profileItem = new TreeViewItem
                                    {
                                        Header = $"Профиль {profileNumber}",
                                        Tag = $"Profile_{profileId}"
                                    };

                                    siteItem.Items.Add(profileItem);
                                }
                                reader3.Close();
                            }

                            projectItem.Items.Add(siteItem);
                        }
                        reader2.Close();
                    }

                    NavigationTree.Items.Add(projectItem);
                }
                reader.Close();

                UpdateStatus("Дерево навигации загружено");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки дерева навигации: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                UpdateStatus($"Ошибка: {ex.Message}");
            }
        }

        private void RefreshNavigationTree()
        {
            string? selectedTag = null;
            if (NavigationTree.SelectedItem is TreeViewItem selectedItem && selectedItem.Tag != null)
            {
                selectedTag = selectedItem.Tag.ToString();
            }

            LoadNavigationTree();

            if (!string.IsNullOrEmpty(selectedTag))
            {
                RestoreTreeViewSelection(NavigationTree, selectedTag);
            }
        }

        private void RestoreTreeViewSelection(ItemsControl itemsControl, string tag)
        {
            foreach (var item in itemsControl.Items)
            {
                if (item is TreeViewItem treeItem)
                {
                    if (treeItem.Tag?.ToString() == tag)
                    {
                        treeItem.IsSelected = true;
                        treeItem.BringIntoView();
                        return;
                    }

                    if (treeItem.HasItems)
                    {
                        RestoreTreeViewSelection(treeItem, tag);
                    }
                }
            }
        }

        private void InitializeChart()
        {
            GravityChart.Series = new SeriesCollection
            {
                new LineSeries
                {
                    Title = "Измерения",
                    Values = measurementValues,
                    StrokeThickness = 2,
                    PointGeometrySize = 8,
                    Fill = System.Windows.Media.Brushes.Transparent,
                    Stroke = System.Windows.Media.Brushes.DodgerBlue
                },
                new LineSeries
                {
                    Title = "Синтетические данные",
                    Values = syntheticValues,
                    StrokeThickness = 2,
                    PointGeometrySize = 8,
                    Fill = System.Windows.Media.Brushes.Transparent,
                    Stroke = System.Windows.Media.Brushes.OrangeRed,
                    StrokeDashArray = new System.Windows.Media.DoubleCollection { 5, 5 }
                }
            };

            GravityChart.AxisX = new AxesCollection
            {
                new Axis
                {
                    Title = "Пикет (м)",
                    Labels = stationLabels,
                    FontSize = 10
                }
            };

            GravityChart.AxisY = new AxesCollection
            {
                new Axis
                {
                    Title = "Гравитация (mGal)",
                    FontSize = 10,
                    LabelFormatter = value => value.ToString("F2", CultureInfo.InvariantCulture)
                }
            };
        }

        private void LoadTable(string tableName)
        {
            try
            {
                currentTable = tableName;
                using SqlConnection conn = new SqlConnection(connectionString);
                conn.Open();

                string query = $"SELECT * FROM [{tableName}]";

                if (!string.IsNullOrEmpty(currentFilter))
                {
                    query = ApplyFilterToQuery(query, currentFilter);
                }

                SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                currentDataTable = new DataTable();
                adapter.Fill(currentDataTable);

                MainGrid.ItemsSource = currentDataTable.DefaultView;
                UpdateStatus($"Загружено {currentDataTable.Rows.Count} записей из {tableName}");

                if (tableName == "Projects" || tableName == "Sites" || tableName == "Profiles")
                {
                    RefreshNavigationTree();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                UpdateStatus($"Ошибка: {ex.Message}");
            }
        }

        private void LoadMeasurementsForProfile(string profileId)
        {
            try
            {
                using SqlConnection conn = new SqlConnection(connectionString);
                conn.Open();

                string query = @"
                    SELECT m.*, s.StationNumber, s.StationMeters
                    FROM Measurements m
                    INNER JOIN Stations s ON m.StationID = s.StationID
                    WHERE s.ProfileID = @ProfileID
                    ORDER BY s.StationMeters";

                SqlDataAdapter adapter = new SqlDataAdapter();
                adapter.SelectCommand = new SqlCommand(query, conn);
                adapter.SelectCommand.Parameters.AddWithValue("@ProfileID", profileId);

                currentDataTable = new DataTable();
                adapter.Fill(currentDataTable);

                MainGrid.ItemsSource = currentDataTable.DefaultView;
                currentTable = "Measurements";

                UpdateChart(profileId);

                DetailsText.Text = "Выберите объект...";
                UpdateStatus($"Загружено {currentDataTable.Rows.Count} измерений для профиля");
                DrawSurveyProfile();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки измерений: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                UpdateStatus($"Ошибка: {ex.Message}");
            }
        }

        private void UpdateChart(string profileId)
        {
            try
            {
                using SqlConnection conn = new SqlConnection(connectionString);
                conn.Open();

                string measurementsQuery = @"
                    SELECT s.StationMeters, m.InstrumentReading
                    FROM Measurements m
                    INNER JOIN Stations s ON m.StationID = s.StationID
                    WHERE s.ProfileID = @ProfileID
                    ORDER BY s.StationMeters";

                SqlCommand cmd = new SqlCommand(measurementsQuery, conn);
                cmd.Parameters.AddWithValue("@ProfileID", profileId);

                SqlDataReader reader = cmd.ExecuteReader();

                measurementValues.Clear();
                stationLabels.Clear();

                while (reader.Read())
                {
                    double meters = Convert.ToDouble(reader["StationMeters"]);
                    double reading = Convert.ToDouble(reader["InstrumentReading"]);

                    measurementValues.Add(reading);
                    stationLabels.Add($"{meters:F0}");
                }
                reader.Close();

                string syntheticQuery = @"
                    SELECT s.StationMeters, sd.SyntheticGValue
                    FROM SyntheticData sd
                    INNER JOIN Stations s ON sd.StationID = s.StationID
                    WHERE s.ProfileID = @ProfileID
                    ORDER BY s.StationMeters";

                cmd = new SqlCommand(syntheticQuery, conn);
                cmd.Parameters.AddWithValue("@ProfileID", profileId);
                reader = cmd.ExecuteReader();

                syntheticValues.Clear();

                while (reader.Read())
                {
                    double value = Convert.ToDouble(reader["SyntheticGValue"]);
                    syntheticValues.Add(value);
                }
                reader.Close();

                GravityChart.Series[0].Values = measurementValues;
                GravityChart.Series[1].Values = syntheticValues;
                GravityChart.AxisX[0].Labels = stationLabels;

                ChartInfo.Text = $"Профиль: {GetProfileName(profileId)} | Станций: {stationLabels.Count} | " +
                                $"Мин: {(measurementValues.Count > 0 ? measurementValues.Min() : 0):F2} | " +
                                $"Макс: {(measurementValues.Count > 0 ? measurementValues.Max() : 0):F2}";
            }
            catch (Exception ex)
            {
                ChartInfo.Text = $"Ошибка загрузки графика: {ex.Message}";
            }
        }

        private string GetProfileName(string profileId)
        {
            try
            {
                using SqlConnection conn = new SqlConnection(connectionString);
                conn.Open();
                string query = $"SELECT ProfileNumber FROM Profiles WHERE ProfileID = {profileId}";
                SqlCommand cmd = new SqlCommand(query, conn);
                object result = cmd.ExecuteScalar();
                return result?.ToString() ?? profileId;
            }
            catch
            {
                return profileId;
            }
        }

        private List<Station> GetStationsForSite(string siteId)
        {
            List<Station> stations = new List<Station>();

            using SqlConnection conn = new SqlConnection(connectionString);
            conn.Open();

            string query = @"
        SELECT s.Latitude, s.Longitude
        FROM Stations s
        INNER JOIN Profiles p ON s.ProfileID = p.ProfileID
        WHERE p.SiteID = @SiteID";

            using SqlCommand cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@SiteID", siteId);

            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                stations.Add(new Station
                {
                    Latitude = Convert.ToDouble(reader["Latitude"]),
                    Longitude = Convert.ToDouble(reader["Longitude"])
                });
            }

            return stations;
        }

        private List<Station> BuildSiteShape(List<Station> stations)
        {
            var center = new Point(
                stations.Average(s => s.Longitude),
                stations.Average(s => s.Latitude)
            );

            return stations
                .OrderBy(s => Math.Atan2(
                    s.Latitude - center.Y,
                    s.Longitude - center.X))
                .ToList();
        }

        private List<Station> GetConvexHull(List<Station> points)
        {
            if (points.Count < 3) return points;

            // Находим самую левую нижнюю точку
            var start = points.OrderBy(p => p.Longitude).ThenBy(p => p.Latitude).First();

            // Сортируем по полярному углу
            var sorted = points.OrderBy(p => Math.Atan2(p.Latitude - start.Latitude, p.Longitude - start.Longitude)).ToList();

            var hull = new List<Station>();

            foreach (var p in sorted)
            {
                while (hull.Count >= 2 && Cross(hull[hull.Count - 2], hull[hull.Count - 1], p) <= 0)
                    hull.RemoveAt(hull.Count - 1);
                hull.Add(p);
            }

            return hull;
        }


        private double Cross(Station a, Station b, Station c)
        {
            return (b.Longitude - a.Longitude) * (c.Latitude - a.Latitude)
                 - (b.Latitude - a.Latitude) * (c.Longitude - a.Longitude);
        }

        private double Distance(Station s, double lat, double lon)
        {
            double dLat = s.Latitude - lat;
            double dLon = s.Longitude - lon;
            return dLat * dLat + dLon * dLon;
        }

        private List<Station> FilterLocalCluster(List<Station> stations)
        {
            // центр масс
            double centerLat = stations.Average(s => s.Latitude);
            double centerLon = stations.Average(s => s.Longitude);

            // считаем расстояние и убираем выбросы
            double maxDistance = stations
                .Select(s => Distance(s, centerLat, centerLon))
                .OrderBy(d => d)
                .Median() * 2.5; // адаптивный порог

            return stations
                .Where(s => Distance(s, centerLat, centerLon) <= maxDistance)
                .ToList();
        }

        private void LoadProfilesForSite(string siteId)
        {
            try
            {
                currentSiteId = siteId;
                using SqlConnection conn = new SqlConnection(connectionString);
                conn.Open();

                string query = $"SELECT * FROM Profiles WHERE SiteID = {siteId}";
                SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                currentDataTable = new DataTable();
                adapter.Fill(currentDataTable);

                MainGrid.ItemsSource = currentDataTable.DefaultView;
                currentTable = "Profiles";

                UpdateStatus($"Загружено {currentDataTable.Rows.Count} профилей для участка");

                measurementValues.Clear();
                syntheticValues.Clear();
                stationLabels.Clear();
                GravityChart.Series[0].Values = measurementValues;
                GravityChart.Series[1].Values = syntheticValues;
                GravityChart.AxisX[0].Labels = stationLabels;
                ChartInfo.Text = "Выберите профиль для отображения графика";
                var stations = GetStationsForSite(siteId);

                MessageBox.Show(
                    $"SITE: {siteId}\n" +
                    $"COUNT: {stations.Count}\n" +
                    $"MIN LAT: {stations.Min(s => s.Latitude)}\n" +
                    $"MAX LAT: {stations.Max(s => s.Latitude)}\n" +
                    $"MIN LON: {stations.Min(s => s.Longitude)}\n" +
                    $"MAX LON: {stations.Max(s => s.Longitude)}"
                );
                DrawSiteContour(stations);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки профилей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                UpdateStatus($"Ошибка: {ex.Message}");
            }
        }

        private string ApplyFilterToQuery(string query, string filter)
        {
            if (currentDataTable.Columns.Count > 0)
            {
                var textColumns = currentDataTable.Columns.Cast<DataColumn>()
                    .Where(c => c.DataType == typeof(string) || c.DataType == typeof(int) || c.DataType == typeof(decimal))
                    .Select(c => c.ColumnName)
                    .ToList();

                if (textColumns.Any())
                {
                    var conditions = textColumns.Select(col => $"[{col}] LIKE '%{filter.Replace("'", "''")}%'");
                    return $"{query.Split("WHERE")[0]} WHERE {string.Join(" OR ", conditions)}";
                }
            }
            return query;
        }

        private void ReloadData()
        {
            LoadTable(currentTable);
            RefreshNavigationTree();
        }

        private void Tab_Click(object sender, RoutedEventArgs e)
        {
            Button? btn = sender as Button;
            if (btn == null) return;

            string tab = btn.Content.ToString() ?? "";

            if (tabToTable.ContainsKey(tab))
            {
                string tableName = tabToTable[tab];
                currentFilter = "";
                if (FilterTextBox != null)
                {
                    FilterTextBox.Text = "";
                }
                LoadTable(tableName);
                ClearTreeViewSelection();

                measurementValues.Clear();
                syntheticValues.Clear();
                stationLabels.Clear();
                if (GravityChart != null && GravityChart.Series != null && GravityChart.AxisX != null)
                {
                    GravityChart.Series[0].Values = measurementValues;
                    GravityChart.Series[1].Values = syntheticValues;
                    if (GravityChart.AxisX.Count > 0)
                        GravityChart.AxisX[0].Labels = stationLabels;
                }
                if (ChartInfo != null)
                    ChartInfo.Text = "Выберите профиль для отображения графика";
            }
        }

        private void ClearTreeViewSelection()
        {
            if (NavigationTree != null && NavigationTree.SelectedItem != null)
            {
                var item = NavigationTree.SelectedItem as TreeViewItem;
                if (item != null)
                {
                    item.IsSelected = false;
                }
            }
        }

        private void ApplyFilter_Click(object sender, RoutedEventArgs e)
        {
            if (FilterTextBox != null)
            {
                currentFilter = FilterTextBox.Text;
                if (string.IsNullOrEmpty(currentFilter))
                {
                    ClearFilter_Click(sender, e);
                }
                else
                {
                    LoadTable(currentTable);
                }
            }
        }

        private void DrawSurveyProfile()
        {
            try
            {
                SurveyCanvas.Children.Clear();

                if (measurementValues.Count == 0)
                    return;

                double width = SurveyCanvas.ActualWidth;
                if (width == 0) width = 600;

                double height = SurveyCanvas.ActualHeight;
                if (height == 0) height = 150;

                double max = measurementValues.Max();
                double min = measurementValues.Min();

                Polyline line = new Polyline
                {
                    Stroke = Brushes.Blue,
                    StrokeThickness = 2
                };

                for (int i = 0; i < measurementValues.Count; i++)
                {
                    double x = i * (width / measurementValues.Count);
                    double norm = (measurementValues[i] - min) / (max - min + 0.0001);
                    double y = height - norm * height;

                    WpfPoint p = new WpfPoint(x, y);
                    line.Points.Add(p);

                    Ellipse dot = new Ellipse
                    {
                        Width = 6,
                        Height = 6,
                        Fill = Brushes.Red
                    };

                    Canvas.SetLeft(dot, x - 3);
                    Canvas.SetTop(dot, y - 3);

                    SurveyCanvas.Children.Add(dot);
                }

                SurveyCanvas.Children.Add(line);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка построения линии: {ex.Message}");
            }
        }

        private Point ToCanvas(Point geo,
            double width, double height,
            double minLon, double maxLon,
            double minLat, double maxLat)
        {
            double x = (geo.X - minLon) / (maxLon - minLon) * (width - 80) + 40;
            double y = height - ((geo.Y - minLat) / (maxLat - minLat) * (height - 60) + 30);

            return new Point(x, y);
        }

        private void DrawLineFallback(List<Station> stations)
        {
            double width = SurveyCanvas.ActualWidth;
            if (width == 0) width = 600;

            double height = SurveyCanvas.ActualHeight;
            if (height == 0) height = 150;

            var polyline = new Polyline
            {
                Stroke = Brushes.Orange,
                StrokeThickness = 2
            };

            double minLat = stations.Min(s => s.Latitude);
            double maxLat = stations.Max(s => s.Latitude);
            double minLon = stations.Min(s => s.Longitude);
            double maxLon = stations.Max(s => s.Longitude);

            foreach (var s in stations)
            {
                double x = (s.Longitude - minLon) / (maxLon - minLon + 0.0001) * (width - 80) + 40;
                double y = height - ((s.Latitude - minLat) / (maxLat - minLat + 0.0001) * (height - 60) + 30);

                polyline.Points.Add(new Point(x, y));
            }

            SurveyCanvas.Children.Add(polyline);
        }

        private void DrawPoint(Station s, double width, double height)
        {
            var ellipse = new Ellipse
            {
                Width = 6,
                Height = 6,
                Fill = Brushes.Red
            };

            Canvas.SetLeft(ellipse, width / 2);
            Canvas.SetTop(ellipse, height / 2);

            SurveyCanvas.Children.Add(ellipse);
        }

        private void DrawLine(List<Station> stations, double width, double height)
        {
            var line = new Polyline
            {
                Stroke = Brushes.Orange,
                StrokeThickness = 2
            };

            double minLat = stations.Min(s => s.Latitude);
            double maxLat = stations.Max(s => s.Latitude);
            double minLon = stations.Min(s => s.Longitude);
            double maxLon = stations.Max(s => s.Longitude);

            foreach (var s in stations)
            {
                double x = (s.Longitude - minLon) / (maxLon - minLon + 0.0001) * (width - 80) + 40;
                double y = height - ((s.Latitude - minLat) / (maxLat - minLat + 0.0001) * (height - 60) + 30);

                line.Points.Add(new Point(x, y));
            }

            SurveyCanvas.Children.Add(line);
        }

        private void DrawTriangle(List<Station> stations, double width, double height)
        {
            DrawPolygon(stations, width, height);
        }

        private void DrawPolygon(List<Station> stations, double width, double height)
        {
            var hull = GetConvexHull(stations);

            double minLat = hull.Min(s => s.Latitude);
            double maxLat = hull.Max(s => s.Latitude);
            double minLon = hull.Min(s => s.Longitude);
            double maxLon = hull.Max(s => s.Longitude);

            PointCollection points = new PointCollection();

            foreach (var s in hull)
            {
                double x = (s.Longitude - minLon) / (maxLon - minLon + 0.0001) * (width - 80) + 40;
                double y = height - ((s.Latitude - minLat) / (maxLat - minLat + 0.0001) * (height - 60) + 30);

                points.Add(new Point(x, y));
            }

            if (points.Count > 0)
                points.Add(points[0]); // замыкание

            SurveyCanvas.Children.Add(new WpfPolygon
            {
                Stroke = Brushes.DarkGreen,
                Fill = new SolidColorBrush(Color.FromArgb(140, 0, 200, 0)),
                StrokeThickness = 2,
                Points = points
            });
        }

        private void DrawSiteContour(List<Station> stations)
        {
            try
            {
                SurveyCanvas.Children.Clear();
                SurveyCanvas.Background = Brushes.White;

                if (stations == null || stations.Count == 0)
                {
                    TextBlock errorText = new TextBlock
                    {
                        Text = "Нет данных для построения территории",
                        Foreground = Brushes.Red,
                        FontSize = 12
                    };
                    Canvas.SetLeft(errorText, 10);
                    Canvas.SetTop(errorText, 10);
                    SurveyCanvas.Children.Add(errorText);
                    return;
                }

                double width = SurveyCanvas.ActualWidth > 0 ? SurveyCanvas.ActualWidth : 800;
                double height = SurveyCanvas.ActualHeight > 0 ? SurveyCanvas.ActualHeight : 500;

                // РЕАЛЬНЫЕ ГРАНИЦЫ УЧАСТКА (из данных станций)
                double minLat = stations.Min(s => s.Latitude);
                double maxLat = stations.Max(s => s.Latitude);
                double minLon = stations.Min(s => s.Longitude);
                double maxLon = stations.Max(s => s.Longitude);

                // Добавляем отступы 10%
                double latRange = maxLat - minLat;
                double lonRange = maxLon - minLon;
                double latMargin = latRange * 0.1;
                double lonMargin = lonRange * 0.1;

                double plotMinLat = minLat - latMargin;
                double plotMaxLat = maxLat + latMargin;
                double plotMinLon = minLon - lonMargin;
                double plotMaxLon = maxLon + lonMargin;

                // Функция преобразования
                Point Project(double lat, double lon)
                {
                    double x = 80 + (lon - plotMinLon) / (plotMaxLon - plotMinLon) * (width - 160);
                    double y = 40 + (1 - (lat - plotMinLat) / (plotMaxLat - plotMinLat)) * (height - 80);
                    return new Point(x, y);
                }

                // === РИСУЕМ ПРЯМОУГОЛЬНИК ТЕРРИТОРИИ ===
                // Создаем 4 угловые точки прямоугольника
                var territoryPoints = new PointCollection
        {
            Project(minLat, minLon), // Юго-запад
            Project(minLat, maxLon), // Юго-восток
            Project(maxLat, maxLon), // Северо-восток
            Project(maxLat, minLon), // Северо-запад
            Project(minLat, minLon)  // Замыкаем
        };

                var territoryPolygon = new WpfPolygon
                {
                    // ЗАЛИВКА - полупрозрачный зеленый
                    Fill = new SolidColorBrush(Color.FromArgb(100, 100, 200, 100)),
                    // КОНТУР - зеленый
                    Stroke = Brushes.DarkGreen,
                    StrokeThickness = 3,
                    StrokeLineJoin = PenLineJoin.Round,
                    Points = territoryPoints
                };

                SurveyCanvas.Children.Add(territoryPolygon);

                // === РИСУЕМ ТОЧКИ СТАНЦИЙ ===
                foreach (var s in stations)
                {
                    Point p = Project(s.Latitude, s.Longitude);
                    var dot = new Ellipse
                    {
                        Width = 8,
                        Height = 8,
                        Fill = Brushes.Red,
                        Stroke = Brushes.Black,
                        StrokeThickness = 1
                    };
                    Canvas.SetLeft(dot, p.X - 4);
                    Canvas.SetTop(dot, p.Y - 4);
                    SurveyCanvas.Children.Add(dot);
                }

                // === РИСУЕМ ЛИНИИ ПРОФИЛЕЙ (соединяем точки) ===
                // Группируем точки по профилям (если есть данные)
                var profileLines = new Polyline
                {
                    Stroke = Brushes.Orange,
                    StrokeThickness = 1.5,
                    StrokeDashArray = new DoubleCollection { 4, 2 }
                };

                // Сортируем точки по долготе (для отображения связей)
                var sortedStations = stations.OrderBy(s => s.Longitude).ThenBy(s => s.Latitude).ToList();
                foreach (var s in sortedStations)
                {
                    profileLines.Points.Add(Project(s.Latitude, s.Longitude));
                }
                SurveyCanvas.Children.Add(profileLines);

                // === КООРДИНАТНАЯ СЕТКА ===
                // Вертикальные линии (долгота)
                for (int i = 0; i <= 4; i++)
                {
                    double lon = plotMinLon + (plotMaxLon - plotMinLon) * i / 4;
                    double x = 80 + (lon - plotMinLon) / (plotMaxLon - plotMinLon) * (width - 160);

                    var line = new Line
                    {
                        X1 = x,
                        Y1 = 40,
                        X2 = x,
                        Y2 = height - 40,
                        Stroke = Brushes.LightGray,
                        StrokeThickness = 0.5
                    };
                    SurveyCanvas.Children.Add(line);

                    var label = new TextBlock
                    {
                        Text = $"{lon:F1}°",
                        FontSize = 9,
                        Foreground = Brushes.DarkGray,
                        Background = Brushes.White,
                        Padding = new Thickness(2)
                    };
                    Canvas.SetLeft(label, x - 15);
                    Canvas.SetTop(label, height - 35);
                    SurveyCanvas.Children.Add(label);
                }

                // Горизонтальные линии (широта)
                for (int i = 0; i <= 4; i++)
                {
                    double lat = plotMinLat + (plotMaxLat - plotMinLat) * i / 4;
                    double y = 40 + (1 - (lat - plotMinLat) / (plotMaxLat - plotMinLat)) * (height - 80);

                    var line = new Line
                    {
                        X1 = 80,
                        Y1 = y,
                        X2 = width - 80,
                        Y2 = y,
                        Stroke = Brushes.LightGray,
                        StrokeThickness = 0.5
                    };
                    SurveyCanvas.Children.Add(line);

                    var label = new TextBlock
                    {
                        Text = $"{lat:F1}°",
                        FontSize = 9,
                        Foreground = Brushes.DarkGray,
                        Background = Brushes.White,
                        Padding = new Thickness(2)
                    };
                    Canvas.SetLeft(label, 5);
                    Canvas.SetTop(label, y - 8);
                    SurveyCanvas.Children.Add(label);
                }

                // === ИНФОРМАЦИЯ ===
                var infoBorder = new Border
                {
                    Background = Brushes.LightYellow,
                    BorderBrush = Brushes.Black,
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(5),
                    CornerRadius = new CornerRadius(5)
                };

                string infoText = $"ТЕРРИТОРИЯ УЧАСТКА\n" +
                                 $"Широта: {minLat:F2}° - {maxLat:F2}° ({(maxLat - minLat):F2}°)\n" +
                                 $"Долгота: {minLon:F2}° - {maxLon:F2}° ({(maxLon - minLon):F2}°)\n" +
                                 $"Станций: {stations.Count}";

                var infoBlock = new TextBlock { Text = infoText, FontSize = 10, Foreground = Brushes.Black };
                infoBorder.Child = infoBlock;
                Canvas.SetLeft(infoBorder, 10);
                Canvas.SetTop(infoBorder, 10);
                SurveyCanvas.Children.Add(infoBorder);

                // Подписи углов прямоугольника
                AddCornerLabels(minLat, maxLat, minLon, maxLon, Project);

                UpdateStatus($"Построена территория: {stations.Count} станций, границы: {minLat:F2}°-{maxLat:F2}°, {minLon:F2}°-{maxLon:F2}°");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка построения территории: {ex.Message}");
                UpdateStatus($"Ошибка: {ex.Message}");
            }
        }

        // Добавление подписей углов
        private void AddCornerLabels(double minLat, double maxLat, double minLon, double maxLon, Func<double, double, Point> project)
        {
            var corners = new[]
            {
        new { Lat = minLat, Lon = minLon, Name = "Юго-запад" },
        new { Lat = minLat, Lon = maxLon, Name = "Юго-восток" },
        new { Lat = maxLat, Lon = maxLon, Name = "Северо-восток" },
        new { Lat = maxLat, Lon = minLon, Name = "Северо-запад" }
    };

            foreach (var corner in corners)
            {
                Point p = project(corner.Lat, corner.Lon);

                var label = new TextBlock
                {
                    Text = $"{corner.Name}\n{corner.Lat:F2}°, {corner.Lon:F2}°",
                    FontSize = 8,
                    Foreground = Brushes.DarkGreen,
                    Background = new SolidColorBrush(Color.FromArgb(200, 255, 255, 200)),
                    Padding = new Thickness(3),
                    Margin = new Thickness(2)
                };

                // Корректируем позицию, чтобы не заезжало на полигон
                double left = p.X - 40;
                double top = p.Y - 20;

                if (corner.Name == "Юго-восток") { left = p.X + 5; top = p.Y - 20; }
                if (corner.Name == "Северо-запад") { left = p.X - 40; top = p.Y + 5; }
                if (corner.Name == "Северо-восток") { left = p.X + 5; top = p.Y + 5; }

                Canvas.SetLeft(label, left);
                Canvas.SetTop(label, top);
                SurveyCanvas.Children.Add(label);
            }
        }

        // Вспомогательный метод для отрисовки только точек (если меньше 3)
        private void DrawPointsOnly(List<Station> stations, double width, double height)
        {
            double minLat = stations.Min(s => s.Latitude);
            double maxLat = stations.Max(s => s.Latitude);
            double minLon = stations.Min(s => s.Longitude);
            double maxLon = stations.Max(s => s.Longitude);

            foreach (var s in stations)
            {
                double x = (s.Longitude - minLon) / (maxLon - minLon + 0.0001) * (width - 60) + 30;
                double y = height - ((s.Latitude - minLat) / (maxLat - minLat + 0.0001) * (height - 60) + 30);

                var dot = new Ellipse
                {
                    Width = 6,
                    Height = 6,
                    Fill = Brushes.Red
                };
                Canvas.SetLeft(dot, x - 3);
                Canvas.SetTop(dot, y - 3);
                SurveyCanvas.Children.Add(dot);
            }
        }

        // Добавление подписей координат
        private void AddCoordinateLabels(double minLat, double maxLat, double minLon, double maxLon, double width, double height)
        {
            var labels = new List<TextBlock>();

            // Подпись min Lat
            labels.Add(new TextBlock { Text = $"{minLat:F4}°", FontSize = 9, Foreground = Brushes.Gray });
            Canvas.SetLeft(labels.Last(), 5);
            Canvas.SetTop(labels.Last(), height - 25);

            // Подпись max Lat
            labels.Add(new TextBlock { Text = $"{maxLat:F4}°", FontSize = 9, Foreground = Brushes.Gray });
            Canvas.SetLeft(labels.Last(), 5);
            Canvas.SetTop(labels.Last(), 5);

            // Подпись min Lon
            labels.Add(new TextBlock { Text = $"{minLon:F4}°", FontSize = 9, Foreground = Brushes.Gray });
            Canvas.SetLeft(labels.Last(), width - 60);
            Canvas.SetTop(labels.Last(), height - 15);

            // Подпись max Lon
            labels.Add(new TextBlock { Text = $"{maxLon:F4}°", FontSize = 9, Foreground = Brushes.Gray });
            Canvas.SetLeft(labels.Last(), width - 60);
            Canvas.SetTop(labels.Last(), 5);

            foreach (var label in labels)
                SurveyCanvas.Children.Add(label);
        }

        private void ClearFilter_Click(object sender, RoutedEventArgs e)
        {
            currentFilter = "";
            if (FilterTextBox != null)
            {
                FilterTextBox.Text = "";
            }
            LoadTable(currentTable);
        }

        private void MainGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (MainGrid != null && MainGrid.SelectedItem != null && currentDataTable != null)
            {
                var row = (DataRowView)MainGrid.SelectedItem;
                var details = new System.Text.StringBuilder();

                foreach (DataColumn column in currentDataTable.Columns)
                {
                    string value = row[column.ColumnName]?.ToString() ?? "—";
                    details.AppendLine($"{column.ColumnName}: {value}");
                }

                if (DetailsText != null)
                {
                    DetailsText.Text = details.ToString();
                }

                if (currentDataTable.Rows.Count > 0 && row[0] != null)
                {
                    UpdateStatus($"Выбрана запись #{row[0]}");
                }
            }
            else
            {
                if (DetailsText != null)
                {
                    DetailsText.Text = "Выберите объект...";
                }
            }
        }

        private void NavigationTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (e.NewValue is TreeViewItem item && item.Tag != null)
            {
                string tag = item.Tag.ToString() ?? "";

                if (tag.StartsWith("Profile_"))
                {
                    string[] parts = tag.Split('_');
                    if (parts.Length > 1)
                    {
                        string profileId = parts[1];
                        LoadMeasurementsForProfile(profileId);
                        UpdateStatus($"Загружены измерения для профиля {item.Header}");
                    }
                }
                else if (tag.StartsWith("Site_"))
                {
                    string[] parts = tag.Split('_');
                    if (parts.Length > 1)
                    {
                        string siteId = parts[1];
                        LoadProfilesForSite(siteId);
                        UpdateStatus($"Загружены профили для участка {item.Header}");
                    }
                }
            }
        }

        private void AddRecord_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new RecordDialog(currentTable, null);
            if (dialog.ShowDialog() == true)
            {
                if (dialog.ExecuteInsert(connectionString))
                {
                    ReloadData();
                    UpdateStatus("Запись успешно добавлена");
                }
            }
        }

        private void EditRecord_Click(object sender, RoutedEventArgs e)
        {
            if (MainGrid == null || MainGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите запись для редактирования", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var row = (DataRowView)MainGrid.SelectedItem;
            var dialog = new RecordDialog(currentTable, row);
            if (dialog.ShowDialog() == true)
            {
                if (dialog.ExecuteUpdate(connectionString))
                {
                    ReloadData();
                    UpdateStatus("Запись успешно обновлена");
                }
            }
        }

        private void DeleteRecord_Click(object sender, RoutedEventArgs e)
        {
            if (MainGrid == null || MainGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите запись для удаления", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show("Удалить выбранную запись?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    var row = (DataRowView)MainGrid.SelectedItem;
                    int id = Convert.ToInt32(row[0]);

                    using SqlConnection conn = new SqlConnection(connectionString);
                    conn.Open();

                    string query = $"DELETE FROM [{currentTable}] WHERE Id = {id}";
                    using SqlCommand cmd = new SqlCommand(query, conn);
                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        ReloadData();
                        UpdateStatus("Запись удалена");
                        if (DetailsText != null)
                        {
                            DetailsText.Text = "Выберите объект...";
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void UpdateStatus(string message)
        {
            if (StatusText != null)
            {
                StatusText.Text = $"[{DateTime.Now:HH:mm:ss}] {message}";
            }
        }
    }
}