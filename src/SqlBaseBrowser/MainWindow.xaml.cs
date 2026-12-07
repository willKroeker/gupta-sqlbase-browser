using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Win32;
using SqlBaseBrowser.Core;
using SqlBaseBrowser.Core.Data;
using SqlBaseBrowser.Core.Driver;
using SqlBaseBrowser.Core.Export;
using SqlBaseBrowser.Core.Settings;

namespace SqlBaseBrowser;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<TableInfo> tables = [];
    private readonly ICollectionView tableView;
    private readonly SettingsStore settingsStore = SettingsStore.CreateDefault();
    private AppSettings settings = new();
    private SqlBaseDriver? driver;
    private QueryExecutor? executor;
    private DataTable? dataTable;
    private DataTable? sqlTable;
    private int dataSequence;

    public MainWindow()
    {
        InitializeComponent();
        Title = "SQLBase Browser " + GetDisplayVersion();
        tableView = CollectionViewSource.GetDefaultView(tables);
        tableView.Filter = FilterTable;
        TableList.ItemsSource = tableView;
    }

    private int MaxRows =>
        int.TryParse(MaxRowsBox.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var n) && n > 0
            ? n
            : AppSettings.DefaultMaxRows;

    // ---------- Start / Ende ----------

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            settings = SettingsStore.ApplyEnvironment(settingsStore.Load(), Environment.GetEnvironmentVariable);
        }
        catch (Exception ex) when (IsFileError(ex))
        {
            StatusText.Text = "Einstellungen nicht lesbar: " + ex.Message;
        }

        var connection = settings.Connection;
        HostBox.Text = connection.Host;
        PortBox.Text = connection.Port.ToString(CultureInfo.InvariantCulture);
        DbBox.Text = connection.Database;
        UserBox.Text = connection.User;
        PwBox.Password = connection.Password;
        MaxRowsBox.Text = settings.MaxRows.ToString(CultureInfo.CurrentCulture);

        // Automatisch verbinden nur, wenn das Passwort aus SQLBASE_PASSWORD stammt.
        if (connection.Host.Length > 0 && connection.Password.Length > 0)
            Connect();
    }

    private void Window_Closing(object sender, CancelEventArgs e)
    {
        try
        {
            settingsStore.Save(settings with { Connection = ReadConnectionSettings() ?? settings.Connection, MaxRows = MaxRows });
        }
        catch (Exception ex) when (IsFileError(ex))
        {
            Debug.WriteLine("Einstellungen nicht gespeichert: " + ex);
        }
    }

    // ---------- Treiber ----------

    private bool EnsureDriver()
    {
        if (driver is not null)
            return true;

        try
        {
            var path = DriverLocator.CreateDefault().LocateOrThrow(settings.DriverPath);
            driver = SqlBaseDriver.Load(path);
            DriverText.Text = "Treiber " + driver.Version;
            DriverText.ToolTip = driver.Source;
            return true;
        }
        catch (DriverNotFoundException ex)
        {
            StatusText.Text = "SQLBase-Treiber nicht gefunden – über „Treiber…“ auswählen.";
            MessageBox.Show(this,
                ex.Message + "\n\nDer Treiber gehört zu deiner SQLBase-Installation und wird aus Lizenzgründen nicht mitgeliefert. "
                + "Kopiere ihn neben SqlBaseBrowser.exe oder wähle ihn über „Treiber…“ aus.",
                "Treiber fehlt", MessageBoxButton.OK, MessageBoxImage.Information);
            return false;
        }
        catch (Exception ex) when (IsDriverLoadError(ex))
        {
            StatusText.Text = "Treiber konnte nicht geladen werden: " + ex.Message;
            return false;
        }
    }

    private void Driver_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Gupta SQLBase ADO.NET-Treiber wählen",
            Filter = "SQLBase-Treiber|" + DriverLocator.AssemblyFileName + "|Assemblies (*.dll)|*.dll",
            FileName = DriverLocator.AssemblyFileName,
        };
        if (dialog.ShowDialog(this) != true)
            return;

        settings = settings with { DriverPath = dialog.FileName };
        if (driver is not null)
        {
            StatusText.Text = "Treiberpfad gespeichert – wirksam nach Neustart (bereits geladen: " + driver.Source + ").";
            return;
        }

        if (EnsureDriver())
            StatusText.Text = "Treiber geladen: " + driver!.Source;
    }

    // ---------- Verbindung ----------

    private void PwBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            Connect();
    }

    private void Connect_Click(object sender, RoutedEventArgs e) => Connect();

    private ConnectionSettings? ReadConnectionSettings()
    {
        if (!int.TryParse(PortBox.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var port) || port <= 0)
            return null;

        return new ConnectionSettings
        {
            Host = HostBox.Text.Trim(),
            Port = port,
            Database = DbBox.Text.Trim(),
            User = UserBox.Text.Trim(),
            Password = PwBox.Password,
        };
    }

    private async void Connect()
    {
        var connection = ReadConnectionSettings();
        if (connection is null)
        {
            StatusText.Text = "Ungültiger Port.";
            return;
        }

        if (!EnsureDriver())
            return;

        ConnectBtn.IsEnabled = false;
        StatusText.Text = "Verbinde…";
        try
        {
            var candidate = new QueryExecutor(driver!.CreateFactory(connection));
            var result = await Task.Run(() => candidate.Query(Catalog.TablesSql, int.MaxValue));
            executor = candidate;
            settings = settings with { Connection = connection with { Password = "" } };

            tables.Clear();
            foreach (var table in Catalog.ReadTables(result.Table))
                tables.Add(table);

            UpdateCount();
            StatusText.Text = $"Verbunden mit {connection.Describe()} – {tables.Count} Objekte im Katalog.";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Verbindung fehlgeschlagen: " + ex.Message;
        }
        finally
        {
            ConnectBtn.IsEnabled = true;
        }
    }

    // ---------- Tabellenliste ----------

    private bool FilterTable(object item)
    {
        var table = (TableInfo)item;
        if (SystemChk.IsChecked != true && table.IsSystem)
            return false;

        if (ViewsChk.IsChecked != true && table.IsView)
            return false;

        var filter = FilterBox.Text.Trim();
        return filter.Length == 0 || table.DisplayName.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void Filter_Changed(object sender, EventArgs e)
    {
        if (tableView is null)
            return;

        tableView.Refresh();
        UpdateCount();
    }

    private void UpdateCount()
    {
        var visible = 0;
        foreach (var _ in tableView)
            visible++;

        CountText.Text = visible + " von " + tables.Count;
    }

    private void TableList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (TableList.SelectedItem is not TableInfo table)
            return;

        WhereBox.Text = "";
        LoadData();
        LoadColumns(table);
    }

    // ---------- Daten & Spalten ----------

    private void RefreshData_Click(object sender, RoutedEventArgs e) => LoadData();

    private void WhereBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            LoadData();
    }

    private async void LoadData()
    {
        if (TableList.SelectedItem is not TableInfo table || executor is null)
            return;

        var sql = Catalog.SelectSql(table, WhereBox.Text);
        var sequence = ++dataSequence;
        var max = MaxRows;
        var current = executor;
        StatusText.Text = "Lade " + table.DisplayName + "…";
        try
        {
            var result = await Task.Run(() => current.Query(sql, max));
            if (sequence != dataSequence)
                return; // zwischenzeitlich andere Tabelle gewählt

            dataTable = result.Table;
            DataGridData.ItemsSource = result.Table.DefaultView;
            DataInfo.Text = $"{table.DisplayName}: {result.Table.Rows.Count} Zeilen{TruncationHint(result)}";
            StatusText.Text = "Fertig.";
        }
        catch (Exception ex)
        {
            if (sequence != dataSequence)
                return;

            dataTable = null;
            DataGridData.ItemsSource = null;
            DataInfo.Text = "Fehler: " + ex.Message;
            StatusText.Text = "Fehler beim Laden von " + table.DisplayName + ".";
        }
    }

    private async void LoadColumns(TableInfo table)
    {
        if (executor is null)
            return;

        var current = executor;
        try
        {
            var result = await Task.Run(() => current.Query(Catalog.ColumnsSql(table), int.MaxValue));
            if (Equals(TableList.SelectedItem, table))
                ColumnsGrid.ItemsSource = result.Table.DefaultView;
        }
        catch (Exception ex)
        {
            ColumnsGrid.ItemsSource = null;
            StatusText.Text = "Spalten: " + ex.Message;
        }
    }

    private void ExportData_Click(object sender, RoutedEventArgs e)
    {
        var baseName = TableList.SelectedItem is TableInfo table ? table.Creator + "_" + table.Name : "export";
        SaveCsv(dataTable, baseName);
    }

    // ---------- SQL ----------

    private void SqlBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F5 || (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control))
        {
            e.Handled = true;
            RunSql();
        }
    }

    private void Run_Click(object sender, RoutedEventArgs e) => RunSql();

    private async void RunSql()
    {
        if (executor is null)
        {
            SqlInfo.Text = "Nicht verbunden.";
            return;
        }

        var sql = SqlText.Normalize(SqlBox.SelectedText.Trim().Length > 0 ? SqlBox.SelectedText : SqlBox.Text);
        if (sql.Length == 0)
            return;

        var readOnly = SqlText.IsReadOnly(sql);
        if (!readOnly && ReadOnlyChk.IsChecked == true)
        {
            SqlInfo.Text = "Blockiert: '" + SqlText.FirstKeyword(sql) + "' ist nicht lesend. 'Nur lesend' abschalten, um andere Anweisungen auszuführen.";
            return;
        }

        if (!readOnly && MessageBox.Show(this,
                "Diese Anweisung kann Daten ändern:\n\n" + sql + "\n\nWirklich ausführen? (Autocommit ist aktiv.)",
                "Bestätigung", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;

        RunBtn.IsEnabled = false;
        SqlInfo.Text = "Läuft…";
        var stopwatch = Stopwatch.StartNew();
        var current = executor;
        var max = MaxRows;
        try
        {
            if (readOnly)
            {
                var result = await Task.Run(() => current.Query(sql, max));
                sqlTable = result.Table;
                ResultGrid.ItemsSource = result.Table.DefaultView;
                ResultText.Text = TextTableRenderer.Render(result.Table);
                SqlInfo.Text = string.Format(CultureInfo.CurrentCulture, "{0} Zeilen{1}, {2:0.0} s",
                    result.Table.Rows.Count, TruncationHint(result), stopwatch.Elapsed.TotalSeconds);
            }
            else
            {
                var affected = await Task.Run(() => current.Execute(sql));
                sqlTable = null;
                ResultGrid.ItemsSource = null;
                ResultText.Text = "OK, " + affected + " Zeilen betroffen.";
                SqlInfo.Text = ResultText.Text;
            }
        }
        catch (Exception ex)
        {
            sqlTable = null;
            ResultGrid.ItemsSource = null;
            ResultText.Text = "Fehler:\n" + ex.Message;
            SqlInfo.Text = "Fehler (Details in der Text-Ansicht).";
            ViewTextRb.IsChecked = true;
        }
        finally
        {
            RunBtn.IsEnabled = true;
        }
    }

    private void View_Changed(object sender, RoutedEventArgs e)
    {
        if (ResultGrid is null)
            return;

        var text = ViewTextRb.IsChecked == true;
        ResultGrid.Visibility = text ? Visibility.Collapsed : Visibility.Visible;
        ResultText.Visibility = text ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ExportSql_Click(object sender, RoutedEventArgs e) => SaveCsv(sqlTable, "abfrage");

    // ---------- Gemeinsames ----------

    private static bool IsFileError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or System.Security.SecurityException;

    // Typische Fehler von Assembly.LoadFrom und der Typprüfung des Treibers.
    private static bool IsDriverLoadError(Exception ex) =>
        IsFileError(ex) || ex is BadImageFormatException or InvalidOperationException or ArgumentException;

    private static string TruncationHint(QueryResult result) =>
        result.Truncated ? " (abgeschnitten bei Max. Zeilen)" : "";

    private static string GetDisplayVersion()
    {
        var version = typeof(MainWindow).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
        var metadata = version.IndexOf('+');
        return metadata >= 0 ? version.Substring(0, metadata) : version;
    }

    private void SaveCsv(DataTable? table, string baseName)
    {
        if (table is null || table.Rows.Count == 0)
        {
            StatusText.Text = "Keine Daten zum Exportieren.";
            return;
        }

        var dialog = new SaveFileDialog { Filter = "CSV (UTF-8)|*.csv", FileName = baseName + ".csv" };
        if (dialog.ShowDialog(this) != true)
            return;

        try
        {
            CsvExporter.Save(table, dialog.FileName);
            StatusText.Text = table.Rows.Count + " Zeilen gespeichert: " + dialog.FileName;
        }
        catch (Exception ex) when (IsFileError(ex))
        {
            StatusText.Text = "Speichern fehlgeschlagen: " + ex.Message;
        }
    }

    private void Grid_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        // Spaltennamen mit Sonderzeichen ("COUNT( * )", "A.B") sicher binden; '_' im Header nicht als Zugriffstaste.
        var path = "[" + e.PropertyName.Replace("]", "^]") + "]";
        var style = new Style(typeof(TextBlock));
        style.Setters.Add(new Setter(MaxHeightProperty, 40.0));
        style.Setters.Add(new Setter(ToolTipProperty, new Binding(path)));
        e.Column = new DataGridTextColumn
        {
            Header = e.PropertyName.Replace("_", "__"),
            Binding = new Binding(path),
            SortMemberPath = e.PropertyName,
            ElementStyle = style,
        };
    }
}
