using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;

namespace WpfApp1
{
    public partial class RecordDialog : Window
    {
        private string tableName = "";
        private DataRowView? currentRow;
        private Dictionary<string, object> fieldValues = new Dictionary<string, object>();
        private List<KeyValuePair<string, Type>> columns = new List<KeyValuePair<string, Type>>();
        private string primaryKeyColumn = "Id";

        private Dictionary<string, List<string>> comboBoxOptions = new Dictionary<string, List<string>>
        {
            { "ProfileType", new List<string> { "ground", "borehole", "marine" } },
            { "StationType", new List<string> { "main", "control", "reference" } },
            { "WorkType", new List<string> { "Детальная съемка", "Поисковая съемка", "Маршрутная съемка", "Региональная съемка" } },
            { "Role", new List<string> { "Admin", "Geophysicist", "SeniorGeophysicist", "Viewer" } },
            { "Type", new List<string> { "Gravimeter", "GPS", "Altimeter", "Thermometer" } },
            { "ReportType", new List<string> { "PDF", "Excel", "Word", "HTML" } },
            { "AnomalyType", new List<string> { "sphere", "linear", "plate", "fault", "syncline", "anticline" } }
        };

        private Dictionary<string, Dictionary<int, string>> foreignKeyData = new Dictionary<string, Dictionary<int, string>>();

        public RecordDialog(string table, DataRowView? row)
        {
            InitializeComponent();
            tableName = table;
            currentRow = row;

            LoadForeignKeyData();
            GetPrimaryKeyColumn();

            if (row == null)
            {
                TitleText.Text = $"Добавление записи - {table}";
                LoadTableSchema();
            }
            else
            {
                TitleText.Text = $"Редактирование записи - {table}";
                LoadRowData();
            }
        }

        private void GetPrimaryKeyColumn()
        {
            try
            {
                using SqlConnection conn = new SqlConnection(GetConnectionString());
                conn.Open();

                string query = @"
                    SELECT COLUMN_NAME
                    FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE
                    WHERE OBJECTPROPERTY(OBJECT_ID(CONSTRAINT_SCHEMA + '.' + CONSTRAINT_NAME), 'IsPrimaryKey') = 1
                    AND TABLE_NAME = @TableName";

                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@TableName", tableName);
                object result = cmd.ExecuteScalar();

                if (result != null)
                {
                    primaryKeyColumn = result.ToString() ?? "Id";
                }
                else
                {
                    switch (tableName)
                    {
                        case "Projects": primaryKeyColumn = "ProjectID"; break;
                        case "Sites": primaryKeyColumn = "SiteID"; break;
                        case "Profiles": primaryKeyColumn = "ProfileID"; break;
                        case "Stations": primaryKeyColumn = "StationID"; break;
                        case "Measurements": primaryKeyColumn = "MeasurementID"; break;
                        case "Equipment": primaryKeyColumn = "EquipmentID"; break;
                        case "Users": primaryKeyColumn = "UserID"; break;
                        case "Reports": primaryKeyColumn = "ReportID"; break;
                        case "SyntheticData": primaryKeyColumn = "SyntheticID"; break;
                        case "CalculatedResults": primaryKeyColumn = "ResultID"; break;
                        default: primaryKeyColumn = "Id"; break;
                    }
                }
            }
            catch
            {
                switch (tableName)
                {
                    case "Projects": primaryKeyColumn = "ProjectID"; break;
                    case "Sites": primaryKeyColumn = "SiteID"; break;
                    case "Profiles": primaryKeyColumn = "ProfileID"; break;
                    case "Stations": primaryKeyColumn = "StationID"; break;
                    case "Measurements": primaryKeyColumn = "MeasurementID"; break;
                    case "Equipment": primaryKeyColumn = "EquipmentID"; break;
                    case "Users": primaryKeyColumn = "UserID"; break;
                    case "Reports": primaryKeyColumn = "ReportID"; break;
                    case "SyntheticData": primaryKeyColumn = "SyntheticID"; break;
                    case "CalculatedResults": primaryKeyColumn = "ResultID"; break;
                    default: primaryKeyColumn = "Id"; break;
                }
            }
        }

        private void LoadForeignKeyData()
        {
            try
            {
                using SqlConnection conn = new SqlConnection(GetConnectionString());
                conn.Open();

                var sites = new Dictionary<int, string>();
                SqlCommand cmd = new SqlCommand("SELECT SiteID, SiteName FROM Sites", conn);
                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    sites.Add(reader.GetInt32(0), reader.GetString(1));
                }
                reader.Close();
                foreignKeyData["SiteID"] = sites;

                var projects = new Dictionary<int, string>();
                cmd = new SqlCommand("SELECT ProjectID, ProjectName FROM Projects", conn);
                reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    projects.Add(reader.GetInt32(0), reader.GetString(1));
                }
                reader.Close();
                foreignKeyData["ProjectID"] = projects;

                var profiles = new Dictionary<int, string>();
                cmd = new SqlCommand("SELECT ProfileID, ProfileNumber FROM Profiles", conn);
                reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    profiles.Add(reader.GetInt32(0), reader.GetString(1));
                }
                reader.Close();
                foreignKeyData["ProfileID"] = profiles;

                var stations = new Dictionary<int, string>();
                cmd = new SqlCommand("SELECT StationID, StationNumber FROM Stations", conn);
                reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    stations.Add(reader.GetInt32(0), reader.GetString(1));
                }
                reader.Close();
                foreignKeyData["StationID"] = stations;

                var equipment = new Dictionary<int, string>();
                cmd = new SqlCommand("SELECT EquipmentID, SerialNumber FROM Equipment", conn);
                reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    equipment.Add(reader.GetInt32(0), reader.GetString(1));
                }
                reader.Close();
                foreignKeyData["EquipmentID"] = equipment;

                var operators = new Dictionary<int, string>();
                cmd = new SqlCommand("SELECT UserID, Login FROM Users WHERE Role IN ('Geophysicist', 'SeniorGeophysicist', 'Admin')", conn);
                reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    operators.Add(reader.GetInt32(0), reader.GetString(1));
                }
                reader.Close();
                foreignKeyData["OperatorID"] = operators;

                var users = new Dictionary<int, string>();
                cmd = new SqlCommand("SELECT UserID, Login FROM Users", conn);
                reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    users.Add(reader.GetInt32(0), reader.GetString(1));
                }
                reader.Close();
                foreignKeyData["UserID"] = users;
                foreignKeyData["CreatedBy"] = users;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных для выпадающих списков: {ex.Message}");
            }
        }

        private void LoadTableSchema()
        {
            try
            {
                using SqlConnection conn = new SqlConnection(GetConnectionString());
                conn.Open();

                string query = $"SELECT TOP 0 * FROM [{tableName}]";
                using SqlCommand cmd = new SqlCommand(query, conn);
                using SqlDataReader reader = cmd.ExecuteReader(CommandBehavior.SchemaOnly);

                DataTable schema = reader.GetSchemaTable();
                if (schema == null) return;

                columns.Clear();

                foreach (DataRow row in schema.Rows)
                {
                    string columnName = row["ColumnName"].ToString() ?? "";
                    Type? columnType = row["DataType"] as Type;

                    if (columnType == null) continue;

                    bool isIdentity = row["IsIdentity"] != DBNull.Value && (bool)row["IsIdentity"];
                    if (!isIdentity && columnName != primaryKeyColumn)
                    {
                        columns.Add(new KeyValuePair<string, Type>(columnName, columnType));
                    }
                }

                CreateInputFields();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки схемы: {ex.Message}");
            }
        }

        private void CreateInputFields()
        {
            FieldsPanel.Children.Clear();

            foreach (var column in columns)
            {
                string columnName = column.Key;
                Type columnType = column.Value;

                var panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10), Tag = columnName };

                var label = new TextBlock
                {
                    Text = columnName,
                    Width = 120,
                    VerticalAlignment = VerticalAlignment.Center,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 10, 0)
                };

                if (foreignKeyData.ContainsKey(columnName))
                {
                    var comboBox = new ComboBox
                    {
                        Width = 350,
                        Height = 30,
                        Tag = columnName,
                        DisplayMemberPath = "Value",
                        SelectedValuePath = "Key"
                    };

                    var items = new List<KeyValuePair<int, string>>();
                    foreach (var item in foreignKeyData[columnName])
                    {
                        items.Add(new KeyValuePair<int, string>(item.Key, item.Value));
                    }
                    comboBox.ItemsSource = items;

                    if (items.Count > 0)
                    {
                        comboBox.SelectedIndex = 0;
                        fieldValues[columnName] = items[0].Key;
                    }

                    comboBox.SelectionChanged += (s, e) =>
                    {
                        var cb = s as ComboBox;
                        if (cb != null && cb.SelectedItem != null)
                        {
                            var kvp = (KeyValuePair<int, string>)cb.SelectedItem;
                            fieldValues[columnName] = kvp.Key;
                        }
                    };

                    panel.Children.Add(label);
                    panel.Children.Add(comboBox);
                }
                else if (comboBoxOptions.ContainsKey(columnName))
                {
                    var comboBox = new ComboBox
                    {
                        Width = 350,
                        Height = 30,
                        Tag = columnName,
                        ItemsSource = comboBoxOptions[columnName],
                        SelectedIndex = 0
                    };

                    comboBox.SelectionChanged += (s, e) =>
                    {
                        var cb = s as ComboBox;
                        if (cb != null && cb.SelectedItem != null)
                        {
                            fieldValues[columnName] = cb.SelectedItem.ToString();
                        }
                    };

                    fieldValues[columnName] = comboBoxOptions[columnName][0];

                    panel.Children.Add(label);
                    panel.Children.Add(comboBox);
                }
                else if (columnType == typeof(DateTime))
                {
                    var datePicker = new DatePicker
                    {
                        Width = 350,
                        Tag = columnName,
                        SelectedDate = DateTime.Now
                    };

                    datePicker.SelectedDateChanged += (s, e) =>
                    {
                        var dp = s as DatePicker;
                        if (dp != null && dp.SelectedDate.HasValue)
                        {
                            fieldValues[columnName] = dp.SelectedDate.Value;
                        }
                    };

                    fieldValues[columnName] = DateTime.Now;

                    panel.Children.Add(label);
                    panel.Children.Add(datePicker);
                }
                else
                {
                    TextBox textBox = new TextBox
                    {
                        Width = 350,
                        Padding = new Thickness(5),
                        Tag = columnName
                    };

                    textBox.TextChanged += (s, e) =>
                    {
                        fieldValues[columnName] = textBox.Text;
                    };

                    panel.Children.Add(label);
                    panel.Children.Add(textBox);
                    fieldValues[columnName] = "";
                }

                FieldsPanel.Children.Add(panel);
            }
        }

        private void LoadRowData()
        {
            LoadTableSchema();

            if (currentRow == null) return;

            foreach (var field in columns)
            {
                string columnName = field.Key;
                object value = currentRow[columnName];

                if (fieldValues.ContainsKey(columnName))
                {
                    fieldValues[columnName] = value;
                }
            }

            foreach (var child in FieldsPanel.Children)
            {
                if (child is StackPanel panel && panel.Tag != null)
                {
                    string colName = panel.Tag.ToString() ?? "";

                    var comboBox = panel.Children.OfType<ComboBox>().FirstOrDefault();
                    if (comboBox != null && fieldValues.ContainsKey(colName))
                    {
                        if (foreignKeyData.ContainsKey(colName) && fieldValues[colName] is int intValue)
                        {
                            var items = comboBox.ItemsSource as List<KeyValuePair<int, string>>;
                            if (items != null)
                            {
                                var selectedItem = items.FirstOrDefault(x => x.Key == intValue);
                                if (selectedItem.Key != 0)
                                {
                                    comboBox.SelectedItem = selectedItem;
                                }
                            }
                        }
                        else
                        {
                            comboBox.SelectedItem = fieldValues[colName]?.ToString();
                        }
                        continue;
                    }

                    var datePicker = panel.Children.OfType<DatePicker>().FirstOrDefault();
                    if (datePicker != null && fieldValues.ContainsKey(colName))
                    {
                        if (fieldValues[colName] is DateTime dt)
                        {
                            datePicker.SelectedDate = dt;
                        }
                        continue;
                    }

                    var textBox = panel.Children.OfType<TextBox>().FirstOrDefault();
                    if (textBox != null && fieldValues.ContainsKey(colName))
                    {
                        textBox.Text = fieldValues[colName]?.ToString() ?? "";
                    }
                }
            }
        }

        private string GetConnectionString()
        {
            return @"Server=DBSRV\AG2025;Database=""LeymanSE2307g1 Project"";Trusted_Connection=True;TrustServerCertificate=True;";
        }

        public bool ExecuteInsert(string connectionString)
        {
            try
            {
                string columns = string.Join(", ", fieldValues.Keys.Select(k => $"[{k}]"));
                string values = string.Join(", ", fieldValues.Values.Select(v =>
                {
                    if (v is DateTime dt) return $"'{dt:yyyy-MM-dd HH:mm:ss}'";
                    if (v is decimal d) return d.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    if (v is int i) return i.ToString();
                    return $"'{v.ToString().Replace("'", "''")}'";
                }));

                string query = $"INSERT INTO [{tableName}] ({columns}) VALUES ({values})";

                using SqlConnection conn = new SqlConnection(connectionString);
                conn.Open();
                using SqlCommand cmd = new SqlCommand(query, conn);
                cmd.ExecuteNonQuery();

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка добавления: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        public bool ExecuteUpdate(string connectionString)
        {
            try
            {
                if (currentRow == null) return false;

                int id = Convert.ToInt32(currentRow[primaryKeyColumn]);
                var setClauses = new List<string>();

                foreach (var kvp in fieldValues)
                {
                    string value;
                    if (kvp.Value is DateTime dt) value = $"'{dt:yyyy-MM-dd HH:mm:ss}'";
                    else if (kvp.Value is decimal d) value = d.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    else if (kvp.Value is int i) value = i.ToString();
                    else value = $"'{kvp.Value.ToString().Replace("'", "''")}'";

                    setClauses.Add($"[{kvp.Key}] = {value}");
                }

                string query = $"UPDATE [{tableName}] SET {string.Join(", ", setClauses)} WHERE [{primaryKeyColumn}] = {id}";

                using SqlConnection conn = new SqlConnection(connectionString);
                conn.Open();
                using SqlCommand cmd = new SqlCommand(query, conn);
                cmd.ExecuteNonQuery();

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            foreach (var field in fieldValues)
            {
                if (string.IsNullOrWhiteSpace(field.Value?.ToString()))
                {
                    MessageBox.Show($"Поле '{field.Key}' не может быть пустым", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}