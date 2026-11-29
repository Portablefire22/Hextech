namespace Hextech.Config;

public class ServerSettings
{
    public required string Name { get; set; }
    public required int Port { get; set; }
    
    public required string[] Sasl { get; set; }
    
}