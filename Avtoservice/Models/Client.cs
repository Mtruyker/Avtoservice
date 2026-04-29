namespace Avtoservice.Models;

public class Client
{
    public int ClientID { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;

    public override string ToString() => FullName;
}
