using System.Windows;
using Avtoservice.Models;

namespace Avtoservice.Windows;

public partial class ClientEditWindow : Window
{
    public Client Client { get; }

    public ClientEditWindow(Client? client = null)
    {
        InitializeComponent();
        Client = client is null
            ? new Client()
            : new Client
            {
                ClientID = client.ClientID,
                FullName = client.FullName,
                Phone = client.Phone,
                Email = client.Email,
                Address = client.Address
            };

        FullNameTextBox.Text = Client.FullName;
        PhoneTextBox.Text = Client.Phone;
        EmailTextBox.Text = Client.Email;
        AddressTextBox.Text = Client.Address;
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(FullNameTextBox.Text))
        {
            MessageBox.Show("Введите ФИО клиента.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Client.FullName = FullNameTextBox.Text.Trim();
        Client.Phone = PhoneTextBox.Text.Trim();
        Client.Email = EmailTextBox.Text.Trim();
        Client.Address = AddressTextBox.Text.Trim();

        DialogResult = true;
    }
}
