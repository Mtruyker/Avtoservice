using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using Avtoservice.Infrastructure;
using Avtoservice.Models;
using Avtoservice.Windows;
using Microsoft.Data.SqlClient;

namespace Avtoservice;

public partial class MainWindow : Window
{
    private readonly DatabaseService _databaseService = new();

    private List<Client> _clients = [];
    private List<Car> _cars = [];
    private List<DetailItem> _details = [];
    private List<OrderSummary> _orders = [];

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            _databaseService.InitializeDatabase();
            LoadAllData();
            InitializeDates();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"{exception.Message}\n\nПроверьте подключение к SQL Server LocalDB.",
                "Ошибка инициализации",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void LoadAllData()
    {
        _clients = _databaseService.GetClients();
        _cars = _databaseService.GetCars();
        _details = _databaseService.GetDetails();
        _orders = _databaseService.GetOrders();

        ClientsDataGrid.ItemsSource = _clients;
        CarsDataGrid.ItemsSource = _cars;
        DetailsDataGrid.ItemsSource = _details;
        OrdersDataGrid.ItemsSource = _orders;

        OrderClientFilterComboBox.ItemsSource = new List<Client>([new Client { ClientID = 0, FullName = "Все клиенты" }, .. _clients]);
        OrderCarFilterComboBox.ItemsSource = new List<Car>([new Car { CarID = 0, Brand = "Все", Model = "автомобили", Year = 0 }, .. _cars]);
        OrderClientFilterComboBox.SelectedIndex = 0;
        OrderCarFilterComboBox.SelectedIndex = 0;

        ReportOrdersDataGrid.ItemsSource = null;
        ReportOrderCountTextBlock.Text = "Количество заказов: 0";
        ReportTotalTextBlock.Text = "Сумма продаж: 0.00";
    }

    private void InitializeDates()
    {
        if (OrderDateFromPicker.SelectedDate is null)
        {
            OrderDateFromPicker.SelectedDate = DateTime.Today.AddMonths(-1);
            OrderDateToPicker.SelectedDate = DateTime.Today;
            ReportDateFromPicker.SelectedDate = DateTime.Today.AddMonths(-1);
            ReportDateToPicker.SelectedDate = DateTime.Today;
        }
    }

    private void AddClientButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new ClientEditWindow { Owner = this };
        if (window.ShowDialog() == true)
        {
            ExecuteDatabaseAction(() => _databaseService.AddClient(window.Client));
        }
    }

    private void EditClientButton_Click(object sender, RoutedEventArgs e)
    {
        if (ClientsDataGrid.SelectedItem is not Client client)
        {
            ShowSelectMessage("клиента");
            return;
        }

        var window = new ClientEditWindow(client) { Owner = this };
        if (window.ShowDialog() == true)
        {
            ExecuteDatabaseAction(() => _databaseService.UpdateClient(window.Client));
        }
    }

    private void DeleteClientButton_Click(object sender, RoutedEventArgs e)
    {
        if (ClientsDataGrid.SelectedItem is not Client client)
        {
            ShowSelectMessage("клиента");
            return;
        }

        if (ConfirmDelete("клиента"))
        {
            ExecuteDatabaseAction(() => _databaseService.DeleteClient(client.ClientID));
        }
    }

    private void AddCarButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new CarEditWindow { Owner = this };
        if (window.ShowDialog() == true)
        {
            ExecuteDatabaseAction(() => _databaseService.AddCar(window.Car));
        }
    }

    private void EditCarButton_Click(object sender, RoutedEventArgs e)
    {
        if (CarsDataGrid.SelectedItem is not Car car)
        {
            ShowSelectMessage("автомобиль");
            return;
        }

        var window = new CarEditWindow(car) { Owner = this };
        if (window.ShowDialog() == true)
        {
            ExecuteDatabaseAction(() => _databaseService.UpdateCar(window.Car));
        }
    }

    private void DeleteCarButton_Click(object sender, RoutedEventArgs e)
    {
        if (CarsDataGrid.SelectedItem is not Car car)
        {
            ShowSelectMessage("автомобиль");
            return;
        }

        if (ConfirmDelete("автомобиль"))
        {
            ExecuteDatabaseAction(() => _databaseService.DeleteCar(car.CarID));
        }
    }

    private void AddDetailButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new DetailEditWindow { Owner = this };
        if (window.ShowDialog() == true)
        {
            ExecuteDatabaseAction(() => _databaseService.AddDetail(window.Detail));
        }
    }

    private void EditDetailButton_Click(object sender, RoutedEventArgs e)
    {
        if (DetailsDataGrid.SelectedItem is not DetailItem detail)
        {
            ShowSelectMessage("деталь");
            return;
        }

        var window = new DetailEditWindow(detail) { Owner = this };
        if (window.ShowDialog() == true)
        {
            ExecuteDatabaseAction(() => _databaseService.UpdateDetail(window.Detail));
        }
    }

    private void DeleteDetailButton_Click(object sender, RoutedEventArgs e)
    {
        if (DetailsDataGrid.SelectedItem is not DetailItem detail)
        {
            ShowSelectMessage("деталь");
            return;
        }

        if (ConfirmDelete("деталь"))
        {
            ExecuteDatabaseAction(() => _databaseService.DeleteDetail(detail.DetailID));
        }
    }

    private void AddOrderButton_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureOrderDependencies())
        {
            return;
        }

        var window = new OrderEditWindow(_clients, _cars, _details) { Owner = this };
        if (window.ShowDialog() == true)
        {
            ExecuteDatabaseAction(() => _databaseService.SaveOrder(window.Order));
        }
    }

    private void EditOrderButton_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersDataGrid.SelectedItem is not OrderSummary orderSummary)
        {
            ShowSelectMessage("заказ");
            return;
        }

        if (!EnsureOrderDependencies())
        {
            return;
        }

        var order = _databaseService.GetOrder(orderSummary.OrderID);
        var window = new OrderEditWindow(_clients, _cars, _details, order) { Owner = this };
        if (window.ShowDialog() == true)
        {
            ExecuteDatabaseAction(() => _databaseService.SaveOrder(window.Order));
        }
    }

    private void DeleteOrderButton_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersDataGrid.SelectedItem is not OrderSummary order)
        {
            ShowSelectMessage("заказ");
            return;
        }

        if (ConfirmDelete("заказ"))
        {
            ExecuteDatabaseAction(() => _databaseService.DeleteOrder(order.OrderID));
        }
    }

    private void ApplyOrderFilterButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            int? clientId = OrderClientFilterComboBox.SelectedItem is Client client && client.ClientID > 0 ? client.ClientID : null;
            int? carId = OrderCarFilterComboBox.SelectedItem is Car car && car.CarID > 0 ? car.CarID : null;

            _orders = _databaseService.GetOrders(clientId, carId, OrderDateFromPicker.SelectedDate, OrderDateToPicker.SelectedDate);
            OrdersDataGrid.ItemsSource = _orders;
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private void ResetOrderFilterButton_Click(object sender, RoutedEventArgs e)
    {
        OrderClientFilterComboBox.SelectedIndex = 0;
        OrderCarFilterComboBox.SelectedIndex = 0;
        OrderDateFromPicker.SelectedDate = null;
        OrderDateToPicker.SelectedDate = null;
        ExecuteDatabaseAction(() => _orders = _databaseService.GetOrders(), reloadAll: false);
        OrdersDataGrid.ItemsSource = _orders;
    }

    private void BuildReportButton_Click(object sender, RoutedEventArgs e)
    {
        if (ReportDateFromPicker.SelectedDate is null || ReportDateToPicker.SelectedDate is null)
        {
            MessageBox.Show("Укажите начальную и конечную дату периода.", "Отчёт", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (ReportDateFromPicker.SelectedDate > ReportDateToPicker.SelectedDate)
        {
            MessageBox.Show("Дата начала периода не может быть больше даты окончания.", "Отчёт", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var report = _databaseService.GetSalesReport(ReportDateFromPicker.SelectedDate.Value, ReportDateToPicker.SelectedDate.Value);
            ReportOrdersDataGrid.ItemsSource = report.Orders;
            ReportOrderCountTextBlock.Text = $"Количество заказов: {report.OrderCount}";
            ReportTotalTextBlock.Text = $"Сумма продаж: {report.TotalSales.ToString("N2", CultureInfo.InvariantCulture)}";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private void PrintOrderButton_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersDataGrid.SelectedItem is not OrderSummary orderSummary)
        {
            ShowSelectMessage("заказ");
            return;
        }

        try
        {
            var order = _databaseService.GetOrder(orderSummary.OrderID);
            var client = _clients.First(x => x.ClientID == order.ClientID);
            var car = _cars.First(x => x.CarID == order.CarID);

            var document = BuildOrderDocument(orderSummary, order, client, car);
            var printDialog = new PrintDialog();
            if (printDialog.ShowDialog() == true)
            {
                document.PageHeight = printDialog.PrintableAreaHeight;
                document.PageWidth = printDialog.PrintableAreaWidth;
                document.ColumnWidth = printDialog.PrintableAreaWidth;
                printDialog.PrintDocument(((IDocumentPaginatorSource)document).DocumentPaginator, $"Заказ {orderSummary.OrderID}");
            }
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private FlowDocument BuildOrderDocument(OrderSummary summary, OrderEditModel order, Client client, Car car)
    {
        var document = new FlowDocument
        {
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
            FontSize = 12,
            PagePadding = new Thickness(40)
        };

        document.Blocks.Add(new Paragraph(new Run("Заказ на доукомплектование автомобиля"))
        {
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            TextAlignment = TextAlignment.Center
        });

        document.Blocks.Add(new Paragraph(new Run($"Номер заказа: {summary.OrderID}\nДата заказа: {summary.OrderDate:d}")));
        document.Blocks.Add(new Paragraph(new Run(
            $"Клиент: {client.FullName}\nТелефон: {client.Phone}\nEmail: {client.Email}\nАдрес: {client.Address}")));
        document.Blocks.Add(new Paragraph(new Run(
            $"Автомобиль: {car.DisplayName}\nБазовая цена: {car.BasePrice.ToString("N2", CultureInfo.InvariantCulture)}")));

        var table = new Table();
        table.Columns.Add(new TableColumn { Width = new GridLength(260) });
        table.Columns.Add(new TableColumn { Width = new GridLength(90) });
        table.Columns.Add(new TableColumn { Width = new GridLength(100) });
        table.Columns.Add(new TableColumn { Width = new GridLength(100) });

        var rowGroup = new TableRowGroup();
        table.RowGroups.Add(rowGroup);

        var headerRow = new TableRow();
        rowGroup.Rows.Add(headerRow);
        AddCell(headerRow, "Деталь", true);
        AddCell(headerRow, "Кол-во", true);
        AddCell(headerRow, "Цена", true);
        AddCell(headerRow, "Сумма", true);

        foreach (var line in order.Details)
        {
            var row = new TableRow();
            rowGroup.Rows.Add(row);
            AddCell(row, line.DetailName);
            AddCell(row, line.Quantity.ToString());
            AddCell(row, line.Price.ToString("N2", CultureInfo.InvariantCulture));
            AddCell(row, line.Sum.ToString("N2", CultureInfo.InvariantCulture));
        }

        document.Blocks.Add(table);
        document.Blocks.Add(new Paragraph(new Run($"Итоговая сумма: {summary.TotalSum.ToString("N2", CultureInfo.InvariantCulture)}"))
        {
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            TextAlignment = TextAlignment.Right
        });

        return document;
    }

    private static void AddCell(TableRow row, string text, bool isHeader = false)
    {
        row.Cells.Add(new TableCell(new Paragraph(new Run(text)))
        {
            BorderBrush = System.Windows.Media.Brushes.Gray,
            BorderThickness = new Thickness(0.5),
            Padding = new Thickness(6),
            FontWeight = isHeader ? FontWeights.Bold : FontWeights.Regular
        });
    }

    private void ExecuteDatabaseAction(Action action, bool reloadAll = true)
    {
        try
        {
            action();
            if (reloadAll)
            {
                LoadAllData();
            }
        }
        catch (SqlException exception) when (exception.Number == 547)
        {
            MessageBox.Show(
                "Операция не выполнена: запись используется в заказах и не может быть удалена.",
                "Ограничение целостности",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private bool EnsureOrderDependencies()
    {
        if (_clients.Count == 0)
        {
            MessageBox.Show("Сначала добавьте хотя бы одного клиента.", "Заказы", MessageBoxButton.OK, MessageBoxImage.Information);
            return false;
        }

        if (_cars.Count == 0)
        {
            MessageBox.Show("Сначала добавьте хотя бы один автомобиль.", "Заказы", MessageBoxButton.OK, MessageBoxImage.Information);
            return false;
        }

        return true;
    }

    private static bool ConfirmDelete(string entityName)
    {
        return MessageBox.Show(
                   $"Удалить выбранный объект: {entityName}?",
                   "Подтверждение",
                   MessageBoxButton.YesNo,
                   MessageBoxImage.Question) == MessageBoxResult.Yes;
    }

    private static void ShowSelectMessage(string entityName)
    {
        MessageBox.Show($"Сначала выберите {entityName}.", "Выбор записи", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private static void ShowError(Exception exception)
    {
        MessageBox.Show(exception.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
