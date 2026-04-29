using Avtoservice.Models;
using Microsoft.Data.SqlClient;

namespace Avtoservice.Infrastructure;

public class DatabaseService
{
    public void InitializeDatabase()
    {
        using (var masterConnection = new SqlConnection(DatabaseConfig.MasterConnectionString))
        {
            masterConnection.Open();
            using var command = masterConnection.CreateCommand();
            command.CommandText =
                $"""
                 IF DB_ID(N'{DatabaseConfig.DatabaseName}') IS NULL
                 BEGIN
                     CREATE DATABASE [{DatabaseConfig.DatabaseName}];
                 END
                 """;
            command.ExecuteNonQuery();
        }

        using var connection = new SqlConnection(DatabaseConfig.DatabaseConnectionString);
        connection.Open();
        using var setupCommand = connection.CreateCommand();
        setupCommand.CommandText =
            """
            IF OBJECT_ID('dbo.Clients', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.Clients (
                    ClientID INT IDENTITY(1,1) PRIMARY KEY,
                    FullName NVARCHAR(100) NOT NULL,
                    Phone NVARCHAR(20) NOT NULL DEFAULT N'',
                    Email NVARCHAR(100) NOT NULL DEFAULT N'',
                    Address NVARCHAR(200) NOT NULL DEFAULT N''
                );
            END;

            IF OBJECT_ID('dbo.Cars', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.Cars (
                    CarID INT IDENTITY(1,1) PRIMARY KEY,
                    Brand NVARCHAR(50) NOT NULL,
                    Model NVARCHAR(50) NOT NULL,
                    [Year] INT NOT NULL,
                    BasePrice DECIMAL(12,2) NOT NULL CHECK (BasePrice >= 0)
                );
            END;

            IF OBJECT_ID('dbo.Details', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.Details (
                    DetailID INT IDENTITY(1,1) PRIMARY KEY,
                    DetailName NVARCHAR(100) NOT NULL,
                    Price DECIMAL(12,2) NOT NULL CHECK (Price >= 0),
                    Description NVARCHAR(300) NOT NULL DEFAULT N''
                );
            END;

            IF OBJECT_ID('dbo.Orders', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.Orders (
                    OrderID INT IDENTITY(1,1) PRIMARY KEY,
                    ClientID INT NOT NULL,
                    CarID INT NOT NULL,
                    OrderDate DATE NOT NULL,
                    TotalSum DECIMAL(12,2) NOT NULL CHECK (TotalSum >= 0),
                    CONSTRAINT FK_Orders_Clients FOREIGN KEY (ClientID) REFERENCES dbo.Clients(ClientID),
                    CONSTRAINT FK_Orders_Cars FOREIGN KEY (CarID) REFERENCES dbo.Cars(CarID)
                );
            END;

            IF OBJECT_ID('dbo.OrderDetails', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.OrderDetails (
                    OrderDetailID INT IDENTITY(1,1) PRIMARY KEY,
                    OrderID INT NOT NULL,
                    DetailID INT NOT NULL,
                    Quantity INT NOT NULL CHECK (Quantity > 0),
                    Price DECIMAL(12,2) NOT NULL CHECK (Price >= 0),
                    [Sum] DECIMAL(12,2) NOT NULL CHECK ([Sum] >= 0),
                    CONSTRAINT FK_OrderDetails_Orders FOREIGN KEY (OrderID) REFERENCES dbo.Orders(OrderID) ON DELETE CASCADE,
                    CONSTRAINT FK_OrderDetails_Details FOREIGN KEY (DetailID) REFERENCES dbo.Details(DetailID)
                );
            END;
            """;
        setupCommand.ExecuteNonQuery();
    }

    public List<Client> GetClients()
    {
        var items = new List<Client>();
        const string sql = "SELECT ClientID, FullName, Phone, Email, Address FROM dbo.Clients ORDER BY FullName";

        using var connection = OpenConnection();
        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            items.Add(new Client
            {
                ClientID = reader.GetInt32(0),
                FullName = reader.GetString(1),
                Phone = reader.GetString(2),
                Email = reader.GetString(3),
                Address = reader.GetString(4)
            });
        }

        return items;
    }

    public List<Car> GetCars()
    {
        var items = new List<Car>();
        const string sql = "SELECT CarID, Brand, Model, [Year], BasePrice FROM dbo.Cars ORDER BY Brand, Model, [Year]";

        using var connection = OpenConnection();
        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            items.Add(new Car
            {
                CarID = reader.GetInt32(0),
                Brand = reader.GetString(1),
                Model = reader.GetString(2),
                Year = reader.GetInt32(3),
                BasePrice = reader.GetDecimal(4)
            });
        }

        return items;
    }

    public List<DetailItem> GetDetails()
    {
        var items = new List<DetailItem>();
        const string sql = "SELECT DetailID, DetailName, Price, Description FROM dbo.Details ORDER BY DetailName";

        using var connection = OpenConnection();
        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            items.Add(new DetailItem
            {
                DetailID = reader.GetInt32(0),
                DetailName = reader.GetString(1),
                Price = reader.GetDecimal(2),
                Description = reader.GetString(3)
            });
        }

        return items;
    }

    public List<OrderSummary> GetOrders(int? clientId = null, int? carId = null, DateTime? dateFrom = null, DateTime? dateTo = null)
    {
        var items = new List<OrderSummary>();
        const string sql =
            """
            SELECT o.OrderID, o.ClientID, o.CarID, o.OrderDate, o.TotalSum,
                   c.FullName,
                   CONCAT(cr.Brand, N' ', cr.Model, N' (', cr.[Year], N')') AS CarName
            FROM dbo.Orders o
            INNER JOIN dbo.Clients c ON c.ClientID = o.ClientID
            INNER JOIN dbo.Cars cr ON cr.CarID = o.CarID
            WHERE (@ClientID IS NULL OR o.ClientID = @ClientID)
              AND (@CarID IS NULL OR o.CarID = @CarID)
              AND (@DateFrom IS NULL OR o.OrderDate >= @DateFrom)
              AND (@DateTo IS NULL OR o.OrderDate <= @DateTo)
            ORDER BY o.OrderDate DESC, o.OrderID DESC
            """;

        using var connection = OpenConnection();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@ClientID", (object?)clientId ?? DBNull.Value);
        command.Parameters.AddWithValue("@CarID", (object?)carId ?? DBNull.Value);
        command.Parameters.AddWithValue("@DateFrom", (object?)dateFrom?.Date ?? DBNull.Value);
        command.Parameters.AddWithValue("@DateTo", (object?)dateTo?.Date ?? DBNull.Value);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            items.Add(new OrderSummary
            {
                OrderID = reader.GetInt32(0),
                ClientID = reader.GetInt32(1),
                CarID = reader.GetInt32(2),
                OrderDate = reader.GetDateTime(3),
                TotalSum = reader.GetDecimal(4),
                ClientName = reader.GetString(5),
                CarName = reader.GetString(6)
            });
        }

        return items;
    }

    public OrderEditModel GetOrder(int orderId)
    {
        using var connection = OpenConnection();
        using var orderCommand = new SqlCommand(
            "SELECT OrderID, ClientID, CarID, OrderDate, TotalSum FROM dbo.Orders WHERE OrderID = @OrderID",
            connection);
        orderCommand.Parameters.AddWithValue("@OrderID", orderId);

        using var orderReader = orderCommand.ExecuteReader();
        if (!orderReader.Read())
        {
            throw new InvalidOperationException("Заказ не найден.");
        }

        var model = new OrderEditModel
        {
            OrderID = orderReader.GetInt32(0),
            ClientID = orderReader.GetInt32(1),
            CarID = orderReader.GetInt32(2),
            OrderDate = orderReader.GetDateTime(3),
            TotalSum = orderReader.GetDecimal(4)
        };
        orderReader.Close();

        using var detailsCommand = new SqlCommand(
            """
            SELECT od.OrderDetailID, od.DetailID, d.DetailName, od.Quantity, od.Price
            FROM dbo.OrderDetails od
            INNER JOIN dbo.Details d ON d.DetailID = od.DetailID
            WHERE od.OrderID = @OrderID
            ORDER BY d.DetailName
            """,
            connection);
        detailsCommand.Parameters.AddWithValue("@OrderID", orderId);

        using var detailsReader = detailsCommand.ExecuteReader();
        while (detailsReader.Read())
        {
            model.Details.Add(new OrderDetailLine
            {
                OrderDetailID = detailsReader.GetInt32(0),
                DetailID = detailsReader.GetInt32(1),
                DetailName = detailsReader.GetString(2),
                Quantity = detailsReader.GetInt32(3),
                Price = detailsReader.GetDecimal(4)
            });
        }

        return model;
    }

    public SalesReport GetSalesReport(DateTime dateFrom, DateTime dateTo)
    {
        var orders = GetOrders(dateFrom: dateFrom, dateTo: dateTo);
        return new SalesReport
        {
            Orders = orders,
            OrderCount = orders.Count,
            TotalSales = orders.Sum(x => x.TotalSum)
        };
    }

    public void AddClient(Client client)
    {
        ExecuteNonQuery(
            "INSERT INTO dbo.Clients (FullName, Phone, Email, Address) VALUES (@FullName, @Phone, @Email, @Address)",
            command =>
            {
                command.Parameters.AddWithValue("@FullName", client.FullName);
                command.Parameters.AddWithValue("@Phone", client.Phone);
                command.Parameters.AddWithValue("@Email", client.Email);
                command.Parameters.AddWithValue("@Address", client.Address);
            });
    }

    public void UpdateClient(Client client)
    {
        ExecuteNonQuery(
            "UPDATE dbo.Clients SET FullName = @FullName, Phone = @Phone, Email = @Email, Address = @Address WHERE ClientID = @ClientID",
            command =>
            {
                command.Parameters.AddWithValue("@ClientID", client.ClientID);
                command.Parameters.AddWithValue("@FullName", client.FullName);
                command.Parameters.AddWithValue("@Phone", client.Phone);
                command.Parameters.AddWithValue("@Email", client.Email);
                command.Parameters.AddWithValue("@Address", client.Address);
            });
    }

    public void DeleteClient(int clientId)
    {
        ExecuteNonQuery("DELETE FROM dbo.Clients WHERE ClientID = @ClientID", command =>
        {
            command.Parameters.AddWithValue("@ClientID", clientId);
        });
    }

    public void AddCar(Car car)
    {
        ExecuteNonQuery(
            "INSERT INTO dbo.Cars (Brand, Model, [Year], BasePrice) VALUES (@Brand, @Model, @Year, @BasePrice)",
            command =>
            {
                command.Parameters.AddWithValue("@Brand", car.Brand);
                command.Parameters.AddWithValue("@Model", car.Model);
                command.Parameters.AddWithValue("@Year", car.Year);
                command.Parameters.AddWithValue("@BasePrice", car.BasePrice);
            });
    }

    public void UpdateCar(Car car)
    {
        ExecuteNonQuery(
            "UPDATE dbo.Cars SET Brand = @Brand, Model = @Model, [Year] = @Year, BasePrice = @BasePrice WHERE CarID = @CarID",
            command =>
            {
                command.Parameters.AddWithValue("@CarID", car.CarID);
                command.Parameters.AddWithValue("@Brand", car.Brand);
                command.Parameters.AddWithValue("@Model", car.Model);
                command.Parameters.AddWithValue("@Year", car.Year);
                command.Parameters.AddWithValue("@BasePrice", car.BasePrice);
            });
    }

    public void DeleteCar(int carId)
    {
        ExecuteNonQuery("DELETE FROM dbo.Cars WHERE CarID = @CarID", command =>
        {
            command.Parameters.AddWithValue("@CarID", carId);
        });
    }

    public void AddDetail(DetailItem detail)
    {
        ExecuteNonQuery(
            "INSERT INTO dbo.Details (DetailName, Price, Description) VALUES (@DetailName, @Price, @Description)",
            command =>
            {
                command.Parameters.AddWithValue("@DetailName", detail.DetailName);
                command.Parameters.AddWithValue("@Price", detail.Price);
                command.Parameters.AddWithValue("@Description", detail.Description);
            });
    }

    public void UpdateDetail(DetailItem detail)
    {
        ExecuteNonQuery(
            "UPDATE dbo.Details SET DetailName = @DetailName, Price = @Price, Description = @Description WHERE DetailID = @DetailID",
            command =>
            {
                command.Parameters.AddWithValue("@DetailID", detail.DetailID);
                command.Parameters.AddWithValue("@DetailName", detail.DetailName);
                command.Parameters.AddWithValue("@Price", detail.Price);
                command.Parameters.AddWithValue("@Description", detail.Description);
            });
    }

    public void DeleteDetail(int detailId)
    {
        ExecuteNonQuery("DELETE FROM dbo.Details WHERE DetailID = @DetailID", command =>
        {
            command.Parameters.AddWithValue("@DetailID", detailId);
        });
    }

    public int SaveOrder(OrderEditModel order)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();

        var car = GetCarById(order.CarID, connection, transaction);
        var total = car.BasePrice + order.Details.Sum(x => x.Sum);
        var orderId = order.OrderID ?? 0;

        if (order.OrderID is null)
        {
            using var insertOrderCommand = new SqlCommand(
                """
                INSERT INTO dbo.Orders (ClientID, CarID, OrderDate, TotalSum)
                OUTPUT INSERTED.OrderID
                VALUES (@ClientID, @CarID, @OrderDate, @TotalSum)
                """,
                connection,
                transaction);
            insertOrderCommand.Parameters.AddWithValue("@ClientID", order.ClientID);
            insertOrderCommand.Parameters.AddWithValue("@CarID", order.CarID);
            insertOrderCommand.Parameters.AddWithValue("@OrderDate", order.OrderDate.Date);
            insertOrderCommand.Parameters.AddWithValue("@TotalSum", total);
            orderId = (int)insertOrderCommand.ExecuteScalar()!;
        }
        else
        {
            using var updateOrderCommand = new SqlCommand(
                """
                UPDATE dbo.Orders
                SET ClientID = @ClientID,
                    CarID = @CarID,
                    OrderDate = @OrderDate,
                    TotalSum = @TotalSum
                WHERE OrderID = @OrderID
                """,
                connection,
                transaction);
            updateOrderCommand.Parameters.AddWithValue("@OrderID", order.OrderID.Value);
            updateOrderCommand.Parameters.AddWithValue("@ClientID", order.ClientID);
            updateOrderCommand.Parameters.AddWithValue("@CarID", order.CarID);
            updateOrderCommand.Parameters.AddWithValue("@OrderDate", order.OrderDate.Date);
            updateOrderCommand.Parameters.AddWithValue("@TotalSum", total);
            updateOrderCommand.ExecuteNonQuery();

            using var deleteDetailsCommand = new SqlCommand(
                "DELETE FROM dbo.OrderDetails WHERE OrderID = @OrderID",
                connection,
                transaction);
            deleteDetailsCommand.Parameters.AddWithValue("@OrderID", order.OrderID.Value);
            deleteDetailsCommand.ExecuteNonQuery();
        }

        foreach (var line in order.Details)
        {
            using var insertDetailCommand = new SqlCommand(
                """
                INSERT INTO dbo.OrderDetails (OrderID, DetailID, Quantity, Price, [Sum])
                VALUES (@OrderID, @DetailID, @Quantity, @Price, @Sum)
                """,
                connection,
                transaction);
            insertDetailCommand.Parameters.AddWithValue("@OrderID", orderId);
            insertDetailCommand.Parameters.AddWithValue("@DetailID", line.DetailID);
            insertDetailCommand.Parameters.AddWithValue("@Quantity", line.Quantity);
            insertDetailCommand.Parameters.AddWithValue("@Price", line.Price);
            insertDetailCommand.Parameters.AddWithValue("@Sum", line.Sum);
            insertDetailCommand.ExecuteNonQuery();
        }

        transaction.Commit();
        return orderId;
    }

    public void DeleteOrder(int orderId)
    {
        ExecuteNonQuery("DELETE FROM dbo.Orders WHERE OrderID = @OrderID", command =>
        {
            command.Parameters.AddWithValue("@OrderID", orderId);
        });
    }

    private Car GetCarById(int carId, SqlConnection connection, SqlTransaction? transaction)
    {
        using var command = new SqlCommand(
            "SELECT CarID, Brand, Model, [Year], BasePrice FROM dbo.Cars WHERE CarID = @CarID",
            connection,
            transaction);
        command.Parameters.AddWithValue("@CarID", carId);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException("Автомобиль не найден.");
        }

        return new Car
        {
            CarID = reader.GetInt32(0),
            Brand = reader.GetString(1),
            Model = reader.GetString(2),
            Year = reader.GetInt32(3),
            BasePrice = reader.GetDecimal(4)
        };
    }

    private SqlConnection OpenConnection()
    {
        var connection = new SqlConnection(DatabaseConfig.DatabaseConnectionString);
        connection.Open();
        return connection;
    }

    private void ExecuteNonQuery(string sql, Action<SqlCommand> configure)
    {
        using var connection = OpenConnection();
        using var command = new SqlCommand(sql, connection);
        configure(command);
        command.ExecuteNonQuery();
    }
}
