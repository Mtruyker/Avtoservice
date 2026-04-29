using System.Globalization;
using System.Windows;
using Avtoservice.Models;

namespace Avtoservice.Windows;

public partial class DetailEditWindow : Window
{
    public DetailItem Detail { get; }

    public DetailEditWindow(DetailItem? detail = null)
    {
        InitializeComponent();
        Detail = detail is null
            ? new DetailItem()
            : new DetailItem
            {
                DetailID = detail.DetailID,
                DetailName = detail.DetailName,
                Price = detail.Price,
                Description = detail.Description
            };

        NameTextBox.Text = Detail.DetailName;
        PriceTextBox.Text = Detail.Price.ToString("0.00", CultureInfo.InvariantCulture);
        DescriptionTextBox.Text = Detail.Description;
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameTextBox.Text))
        {
            MessageBox.Show("Введите название детали.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!decimal.TryParse(PriceTextBox.Text.Replace(',', '.'), CultureInfo.InvariantCulture, out var price) || price < 0)
        {
            MessageBox.Show("Цена должна быть неотрицательной.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Detail.DetailName = NameTextBox.Text.Trim();
        Detail.Price = price;
        Detail.Description = DescriptionTextBox.Text.Trim();

        DialogResult = true;
    }
}
