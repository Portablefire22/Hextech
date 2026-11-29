using Microsoft.Extensions.Configuration;

namespace Hextech.Database;

public static class DatabaseConfig
{
    public static string ConnectionString { get; set; }
    
    static DatabaseConfig()
    {
        var configurationRoot = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json")
            .AddEnvironmentVariables()
            .Build();
        ConnectionString = configurationRoot.GetValue<string>("ConnectionString");
        if (ConnectionString == null) throw new Exception("Connection string not found");
    }

}