using System.Collections.Concurrent;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Xml;
using Hextech.Authentication;
using Hextech.Authentication.Events;
using Hextech.Authentication.Methods;
using Hextech.Xmpp.Elements;
using Hextech.Xmpp.Elements.Binds;
using Hextech.Xmpp.Elements.Features;
using Hextech.Xmpp.Elements.Interfaces;
using Hextech.Xmpp.Elements.Iq;
using Hextech.Xmpp.Elements.Iq.Error;
using Hextech.Xmpp.Query;
using Microsoft.Extensions.Logging;
using ConfigManager = Hextech.Config.ConfigurationManager;

namespace Hextech.Xmpp;

public class XmppClient
{
    private TcpClient _client;
    private Stream _stream;

    private ILogger Logger { get; }

    public bool IsRunning { get; private set; } = false;
    
    private Thread _writeThread;
    private Thread _readThread;
    
    public bool IsEncrypted {  get; private set; } = false;

    public AuthenticationState AuthState { get; private set; } = AuthenticationState.PreAuthentication;
    private XmppAuthenticator Authenticator { get; set; }
    
    public Jid? Jid { get;  set; }
    
    private XmlReader XmlReader { get; set; }
    private StreamWriter StreamWriter { get; set; }
    
    private XmppServer Server { get; }
    
    public Guid Guid { get; } = Guid.NewGuid();
    
    public bool HasHandshaked { get; private set; } = false;
    
    private ConcurrentQueue<IWritableElement> _writeQueue = [];
    
    public EventHandler? OnDisconnectEvent;
    
    public XmppClient(TcpClient client, XmppServer server)
    {
        Logger = LoggingProvider.NewLogger($"Client [{client.Client.RemoteEndPoint}]");

        Server = server;
        
        _client = client;
        _stream = client.GetStream();

        _readThread = new Thread(ReadLoop);
        _writeThread = new Thread(WriteLoop);
    }

    public void Start()
    {
        if (IsRunning) return;
        IsRunning = true;
        _readThread.Start();
        _writeThread.Start();
    }

    private void OnXmlElement(XmlReader reader)
    {
        Logger.LogDebug($"Name: {reader.Name}, Value: {reader.Value}");

        switch (reader.Name)
        {
            case "stream:stream":
                if (!DoHandshake())
                {
                    Disconnect();
                }
                break;
            case "iq":
                var type = reader.GetAttribute("type");
                switch (type)
                {
                    case "set":
                        OnIqSet(reader);
                        break;
                    case "get":
                        OnIqGet(reader);
                        break;
                    default:
                        Logger.LogError($"Invalid IQ Type '{type}'");
                        Disconnect();
                        break;
                }
                break;
            case "message":
                OnMessageElement(reader);
                break;
            case "auth":
                OnAuthElement(reader);
                break;
            case "starttls":
                OnStartTls();
                break;
            case "response":
                if (AuthState != AuthenticationState.Authenticating) return;
                OnAuthElement(reader); 
                break;
            default:
                Logger.LogError($"Invalid XML Node '{reader.Name}'");
                #if !DEBUG
                Disconnect();
                #endif
                break;
        }
    }

    private void OnMessageElement(XmlReader reader)
    {
        var msg = new MessageElement(this);
        msg.Read(reader);
        Logger.LogDebug($"From: {msg.From}, To: {msg.To}, Body: {msg.Body}");
        if (msg.To == null) return;
        var recipient = SessionManager.GetClient(msg.To);
        recipient?.Enqueue(msg);
    }

    private void OnIqSet(XmlReader reader)
    {
        var id = reader.GetAttribute("id");
        if (id == null) return;
        reader.Read();
        switch (reader.Name)
        {
            case "bind":
                OnBind(reader, id);
                break;
            case "query":
                OnSetQuery(reader, id);
                break;
            case "session":
                OnSession(reader, id);
                break;
            default:
                Logger.LogError($"Invalid IQ Set Node '{reader.Name}'");
                Enqueue(new IqElement(IqType.IqError, new NotImplementedError(), id));
                break;
        }
    }

    private void OnSetQuery(XmlReader reader, string id)
    {
        switch (reader.NamespaceURI)
        {
            case "jabber:iq:register":
                OnRegister(reader, id);
                break;
        }
    }

    private void OnRegister(XmlReader reader, string id)
    {
        var registerElement = new RegisterQuery();
        registerElement.Read(reader);
        Logger.LogInformation($"Registering '{registerElement.Username}'...");
        if (registerElement.Username == null || registerElement.Password == null) return;
        var result = AccountManager.RegisterUser(new RegisterArgs(registerElement.Username, registerElement.Password));

        if (result)
        {
            Enqueue(new IqElement(IqType.IqResult, null, id));   
        }
        else
        {
            Enqueue(new IqElement(IqType.IqError, null, id));   
        }
        
    }
    
    private void OnSession(XmlReader reader, string id)
    {
        Enqueue( new IqElement(IqType.IqResult, null, id));
    }

    private void OnBind(XmlReader reader, string id)
    {
        var ns = reader.NamespaceURI;
        switch (ns)
        {
            case "urn:ietf:params:xml:ns:xmpp-bind":
                OnXmppBind(reader, id);
                break;
            default:
                Logger.LogCritical($"Unknown IQ Bind Namespace '{ns}'");
                Disconnect();
                break;
        }
    }

    private void OnXmppBind(XmlReader reader, string id)
    {
        var guid = Guid.NewGuid();
        var resp = new IqElement(IqType.IqResult, 
            new XmppBind(new JidBind(Jid, guid)),
            id);
        Enqueue(resp);
    }
    
    private void OnIqGet(XmlReader reader)
    {
        var id = reader.GetAttribute("id");
        if (id == null) return;
        var target = reader.GetAttribute("to");
        reader.Read();
        switch (reader.Name)
        {
            case "query":
                OnQueryElement(reader, id, target);
                break;
            default:
                Logger.LogError($"Invalid IQ Get Node '{reader.Name}'");
                Enqueue(new IqElement(IqType.IqError, new NotImplementedError(), id, target));
                break;
        }
    }

    private void OnQueryElement(XmlReader reader, string id, string? target)
    {
        var ns = reader.NamespaceURI;
        try
        {
            switch (ns)
            {
                /*case "http://jabber.org/protocol/disco#items":
                    break;
                case "http://jabber.org/protocol/disco#info":
                    break;*/
                case "jabber:iq:register":
                    Enqueue(new IqElement(IqType.IqResult, new QueryElement("jabber:iq:register", [new RegisterResponse()]), id));
                    break;
                case "jabber:iq:roster":
                    OnQueryRoster(reader, id, target);
                    break;
                default:
                    Logger.LogError($"Invalid Query Namesace {ns}");
                    Enqueue(new IqElement(IqType.IqError, new NotImplementedError(), id, target));
                    break;
            }
        }
        catch (NotImplementedException)
        {
            Enqueue(new IqElement(IqType.IqError, new NotImplementedError(), id, target));
        }
    }

    private void OnQueryRoster(XmlReader reader, string id, string? target = null)
    {
        if (target == null)
        {
            IWritableElement[] jids = [.. Server.GetClientJids().Select(x => new RosterQueryItem(x))];
            
            Enqueue(new IqElement(IqType.IqResult, new QueryElement("jabber:iq:roster", jids), id));
        }
        
    }
    
    private void OnIqResult()
    {
        
    }

    private void OnStartTls()
    {
        var proceed = new ProceedElement("urn:ietf:params:xml:ns:xmpp-tls");
        X509Certificate2 certificate = new X509Certificate2(File.ReadAllBytes("camille.pfx"), "wasd");
        var sslStream = new SslStream(_stream);
        Enqueue(proceed);
        
        _stream = sslStream;
        sslStream.AuthenticateAsServer(certificate);
        XmlReader = XmlReader.Create(sslStream);
        StreamWriter = new StreamWriter(sslStream);
        StreamWriter.AutoFlush = true;

        IsEncrypted = true;
    }

    private void OnAuthElement(XmlReader reader)
    {
        AuthenticateUser(reader);
        switch (AuthState)
        {
            case AuthenticationState.Authenticated:
            {
                var response = new SuccessElement(Authenticator.Value!);
                HasHandshaked = true;
                Logger.LogInformation($"Successfully Authenticated as {Jid.FullJID}");
                Enqueue(response);
                XmlReader = XmlReader.Create(_stream);
                SessionManager.AddSession(this);
                break;
            }
            case AuthenticationState.Failed:
                Disconnect();
                break;
        }
    }

    private bool AuthenticateUser(XmlReader reader)
    {
        ScramShaAuthenticationDetails details;
        if (AuthState != AuthenticationState.Authenticating)
        {
            var mechanism = reader.GetAttribute("mechanism");
            Logger.LogInformation($"Mechanism: {mechanism}");
            if (mechanism == null || !ConfigManager.SaslMethods.Contains(mechanism.ToUpperInvariant())) return false;
        }
        reader.Read();
        if (reader.Value.Length == 0) return false;

        var rawData = Convert.FromBase64String(reader.Value);
        var str = Encoding.UTF8.GetString(rawData);
        // TODO grab authenticator automatically with some provider
        details = ScramShaAuthenticationDetails.FromString(str);
        if (AuthState == AuthenticationState.PreAuthentication)
        {
            Logger.LogInformation($"Starting Authentication of {details.Name}");
            Authenticator = new ScramSha256Authenticator(this);
            Jid = new Jid($"{details.Name}@{ConfigManager.HostName}", $"{details.Name}", "");
        }
        AuthState = Authenticator.Authenticate(details);
        return true;
    }

    /// <summary>
    /// Initiates Stream with client, called whenever a client opens a stream
    /// </summary>
    /// <returns></returns>
    private bool DoHandshake()
    {
        // Start stream
        var streamEle = new StreamElement(from: "hextech.net", clientId: Guid.ToString());
        Enqueue(streamEle);

        if (!IsEncrypted)
        {
            // Start negotiation of Stream encryption
            var tls = new StartTlsElement();
            Enqueue(tls);
            return true;
        }

        if (!HasHandshaked)
        {
            // Inform the client of which Authentication methods we offer
            var sendSasl = new XmppFeatures(ConfigManager.SaslFeature);
            Enqueue(sendSasl);
        }
        else
        {
            // Tell the client it must bind a resource to negotiate
            var empty = new XmppFeatures([
                new XmppBind(),
                new SessionFeature()
            ]);
            Enqueue(empty);
        }
        
        return true;
    }

    public void Enqueue(IWritableElement element)
    {
        _writeQueue.Enqueue(element);
    }
    
    private void ReadLoop()
    {
        try
        {
            XmlReader = XmlReader.Create(_stream);
            while (XmlReader.Read())
            {
                if (XmlReader.NodeType is XmlNodeType.Element)
                {
                    OnXmlElement(XmlReader);
                }
            }
        }
        catch (Exception e)
        {
            Logger.LogError(e.ToString());
        }
        finally
        {
            if (IsRunning) Disconnect();
        }
    }

    private void WriteLoop()
    {
        try
        {
            StreamWriter = new StreamWriter(_stream);
            StreamWriter.AutoFlush = true;
            while (true)
            {
                while (_writeQueue.TryDequeue(out var element))
                {
                    element.Write(StreamWriter);
                    Logger.LogDebug($"Wrote {element}");
                }

                Thread.Sleep(10);
            }
        }
        catch (Exception e)
        {
            Logger.LogError(e.ToString());
        }
        finally
        {
            if (IsRunning) Disconnect();
        }
    }

    public void Disconnect()
    {
        IsRunning = false;
        _stream?.Close();
        _client?.Close();
        
        OnDisconnectEvent?.Invoke(this, EventArgs.Empty);
        Logger.LogInformation("Disconnecting...");
    }
}