using System.Net;
using System.Net.Sockets;
using Hextech.Config;
using Hextech.Database;
using Microsoft.Extensions.Logging;

namespace Hextech.Xmpp;

public class XmppServer
{
    private TcpListener _listener;
    
    private ILogger Logger { get; }
    public bool IsRunning { get; private set; }

    
    private List<XmppClient> Clients { get; } = [

    
    ];
    
    public XmppServer()
    {
        Logger = LoggingProvider.NewLogger<XmppServer>();
        
        Logger.LogInformation($"Starting XMPP server as '{ConfigurationManager.HostName}' on Port '{ConfigurationManager.ServerSettings.Port}'");

        var x = new HextechContext();
        Logger.LogInformation($"Valid SASL Methods:");
        foreach (var method in ConfigurationManager.SaslMethods)
        {
            Logger.LogInformation($"  {method}");
        }
        _listener = new TcpListener(IPAddress.Any, ConfigurationManager.ServerSettings.Port);
    }

    public void Listen()
    {
        _listener.Start();
        IsRunning = true;
        _listener.BeginAcceptTcpClient(OnClientAccepted, _listener);
    }


    async void OnClientAccepted(IAsyncResult ar)
    {
        try
        {
            var listener = ar.AsyncState as  TcpListener;
            if (listener == null) return;
            
            var client = listener.EndAcceptTcpClient(ar);

            var remoteEndPoint = client.Client.RemoteEndPoint as IPEndPoint;
            Logger.LogInformation($"Accepting client: {remoteEndPoint?.Address}");
            
            var xmppClient = new XmppClient(client, this);
            Clients.Add(xmppClient);
            
            xmppClient.OnDisconnectEvent += (sender, args) =>
            {
                Clients.Remove(xmppClient);
            };
            xmppClient.Start();
            Logger.LogInformation($"Added client: {remoteEndPoint?.Address}");
        }
        finally
        {
            if (IsRunning)
            {
                _listener.BeginAcceptTcpClient(OnClientAccepted, _listener);
            }
            else
            {
                _listener.Stop();
            }
        }
    }

    public string[] GetClientJids()
    {
        return [.. Clients.Select(x => x.Jid?.FullJID).Where(x => x != null)!];
    }
    
}