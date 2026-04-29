namespace Avtoservice.Infrastructure;

public static class DatabaseConfig
{
    public const string DatabaseName = "DopolnenieAvtoDB";

    public static string MasterConnectionString =>
        @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true;Database=master;";

    public static string DatabaseConnectionString =>
        $@"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true;Database={DatabaseName};";
}
