namespace Avtoservice.Models;

public class Car
{
    public int CarID { get; set; }
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public decimal BasePrice { get; set; }

    public string DisplayName => $"{Brand} {Model} ({Year})";

    public override string ToString() => DisplayName;
}
