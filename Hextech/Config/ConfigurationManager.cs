using Hextech.Xmpp.Elements.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Hextech.Config;

public static class ConfigurationManager
{
    public static string[] SaslMethods => ServerSettings.Sasl; 
    public static XmppFeature SaslFeature { get; }

    public static string HostName => ServerSettings.Name;
    public static ServerSettings ServerSettings { get; }
    
    private static IConfigurationRoot ConfigurationRoot { get; }
    
    static ConfigurationManager()
    {
        ConfigurationRoot = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json")
            .AddEnvironmentVariables()
            .Build();
        
        ServerSettings = ConfigurationRoot.GetRequiredSection("Settings").Get<ServerSettings>()!;
        if (string.IsNullOrEmpty(ServerSettings.Name) || ServerSettings.Port == 0)
        {
            throw new Exception("Invalid server settings");
        }
        SaslFeature = new SaslFeature(SaslMethods);
    }
}