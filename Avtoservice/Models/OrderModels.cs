namespace Avtoservice.Models;

public class OrderSummary
{
    public int OrderID { get; set; }
    public int ClientID { get; set; }
    public int CarID { get; set; }
    public DateTime OrderDate { get; set; }
    public decimal TotalSum { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string CarName { get; set; } = string.Empty;
}

public class OrderDetailLine
{
    public int? OrderDetailID { get; set; }
    public int DetailID { get; set; }
    public string DetailName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Sum => Price * Quantity;
}

public class OrderEditModel
{
    public int? OrderID { get; set; }
    public int ClientID { get; set; }
    public int CarID { get; set; }
    public DateTime OrderDate { get; set; } = DateTime.Today;
    public List<OrderDetailLine> Details { get; set; } = [];
    public decimal TotalSum { get; set; }
}

public class SalesReport
{
    public List<OrderSummary> Orders { get; set; } = [];
    public int OrderCount { get; set; }
    public decimal TotalSales { get; set; }
}
