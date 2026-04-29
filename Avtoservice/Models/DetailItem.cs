namespace Avtoservice.Models;

public class DetailItem
{
    public int DetailID { get; set; }
    public string DetailName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Description { get; set; } = string.Empty;

    public override string ToString() => DetailName;
}
