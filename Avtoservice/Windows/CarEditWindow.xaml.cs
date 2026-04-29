using System.Globalization;
using System.Windows;
using Avtoservice.Models;

namespace Avtoservice.Windows;

public partial class CarEditWindow : Window
{
    public Car Car { get; }

    public CarEditWindow(Car? car = null)
    {
        InitializeComponent();
        Car = car is null
            ? new Car { Year = DateTime.Today.Year }
            : new Car
            {
                CarID = car.CarID,
                Brand = car.Brand,
                Model = car.Model,
                Year = car.Year,
                BasePrice = car.BasePrice
            };

        BrandTextBox.Text = Car.Brand;
        ModelTextBox.Text = Car.Model;
        YearTextBox.Text = Car.Year.ToString();
        BasePriceTextBox.Text = Car.BasePrice.ToString("0.00", CultureInfo.InvariantCulture);
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(BrandTextBox.Text) || string.IsNullOrWhiteSpace(ModelTextBox.Text))
        {
            MessageBox.Show("Укажите марку и модель.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(YearTextBox.Text, out var year) || year < 1900 || year > DateTime.Today.Year + 1)
        {
            MessageBox.Show("Введите корректный год выпуска.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!decimal.TryParse(BasePriceTextBox.Text.Replace(',', '.'), CultureInfo.InvariantCulture, out var basePrice) || basePrice < 0)
        {
            MessageBox.Show("Базовая цена должна быть неотрицательной.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Car.Brand = BrandTextBox.Text.Trim();
        Car.Model = ModelTextBox.Text.Trim();
        Car.Year = year;
        Car.BasePrice = basePrice;

        DialogResult = true;
    }
}
