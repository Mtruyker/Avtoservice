using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Avtoservice.Models;

namespace Avtoservice.Windows;

public partial class OrderEditWindow : Window
{
    private readonly List<Client> _clients;
    private readonly List<Car> _cars;
    private readonly List<DetailItem> _details;
    private readonly ObservableCollection<OrderDetailLine> _orderLines;

    public OrderEditModel Order { get; }

    public OrderEditWindow(
        List<Client> clients,
        List<Car> cars,
        List<DetailItem> details,
        OrderEditModel? order = null)
    {
        InitializeComponent();

        _clients = clients;
        _cars = cars;
        _details = details;
        Order = order ?? new OrderEditModel();
        _orderLines = new ObservableCollection<OrderDetailLine>(Order.Details);

        ClientComboBox.ItemsSource = _clients;
        CarComboBox.ItemsSource = _cars;
        DetailComboBox.ItemsSource = _details;
        DetailsDataGrid.ItemsSource = _orderLines;

        QuantityTextBox.Text = "1";
        OrderDatePicker.SelectedDate = Order.OrderDate == default ? DateTime.Today : Order.OrderDate;

        if (Order.ClientID > 0)
        {
            ClientComboBox.SelectedItem = _clients.FirstOrDefault(x => x.ClientID == Order.ClientID);
        }

        if (Order.CarID > 0)
        {
            CarComboBox.SelectedItem = _cars.FirstOrDefault(x => x.CarID == Order.CarID);
        }

        UpdateBasePrice();
        UpdateTotal();
    }

    private void CarComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateBasePrice();
        UpdateTotal();
    }

    private void AddDetailButton_Click(object sender, RoutedEventArgs e)
    {
        if (DetailComboBox.SelectedItem is not DetailItem detail)
        {
            MessageBox.Show("Выберите деталь.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(QuantityTextBox.Text, out var quantity) || quantity <= 0)
        {
            MessageBox.Show("Количество должно быть положительным числом.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var existingLine = _orderLines.FirstOrDefault(x => x.DetailID == detail.DetailID);
        if (existingLine is null)
        {
            _orderLines.Add(new OrderDetailLine
            {
                DetailID = detail.DetailID,
                DetailName = detail.DetailName,
                Quantity = quantity,
                Price = detail.Price
            });
        }
        else
        {
            existingLine.Quantity += quantity;
            DetailsDataGrid.Items.Refresh();
        }

        UpdateTotal();
    }

    private void RemoveDetailButton_Click(object sender, RoutedEventArgs e)
    {
        if (DetailsDataGrid.SelectedItem is OrderDetailLine line)
        {
            _orderLines.Remove(line);
            UpdateTotal();
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (ClientComboBox.SelectedItem is not Client client)
        {
            MessageBox.Show("Нельзя создать заказ без клиента.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (CarComboBox.SelectedItem is not Car car)
        {
            MessageBox.Show("Нельзя создать заказ без автомобиля.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (OrderDatePicker.SelectedDate is null)
        {
            MessageBox.Show("Укажите дату заказа.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Order.ClientID = client.ClientID;
        Order.CarID = car.CarID;
        Order.OrderDate = OrderDatePicker.SelectedDate.Value.Date;
        Order.Details = _orderLines.ToList();
        Order.TotalSum = car.BasePrice + _orderLines.Sum(x => x.Sum);

        DialogResult = true;
    }

    private void UpdateBasePrice()
    {
        BasePriceTextBlock.Text = CarComboBox.SelectedItem is Car car
            ? $"Базовая цена: {car.BasePrice.ToString("N2", CultureInfo.InvariantCulture)}"
            : "Базовая цена: -";
    }

    private void UpdateTotal()
    {
        var basePrice = CarComboBox.SelectedItem is Car car ? car.BasePrice : 0m;
        var total = basePrice + _orderLines.Sum(x => x.Sum);
        TotalTextBlock.Text = total.ToString("N2", CultureInfo.InvariantCulture);
    }
}
