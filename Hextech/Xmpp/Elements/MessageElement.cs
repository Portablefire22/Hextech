using System.Xml;
using Hextech.Xmpp.Elements.Interfaces;
using Microsoft.Extensions.Logging;

namespace Hextech.Xmpp.Elements;

public class MessageElement : XmppElement, IWritableElement, IReadableElement
{

    public MessageElement(XmppClient? author = null)
    {
        Author = author;
    }

    public XmppClient? Author { get; }
    
    public XmppElement[] Children { get; set; } = [];
    
    private ILogger? Logger { get; set; }
    
    public string Body { get; set; }
    
    public string? Id { get; set; }
    public string? From { get; set; }
    public string? To { get; set; }
    
    public void Write(StreamWriter writer)
    {
        // TODO: Other types
        Id ??= Guid.NewGuid().ToString();
        var str = $"<message type='chat' id='{Id}' from='{From}' to='{To}'>"
            + $"<body>{Body}</body>"
            + $"</message>";
        writer.Write(str);
    }

    public void Read(XmlReader reader)
    {
        var list = new List<XmppElement>();
        using (var innerReader = reader.ReadSubtree())
        {
            while (innerReader.Read())
            {
                if (innerReader.NodeType == XmlNodeType.EndElement) continue;
                switch (innerReader.Name)
                {
                    case "message":
                        Id = reader.GetAttribute("id");
                        To = reader.GetAttribute("to");
                        From = reader.GetAttribute("from");
                        From ??= Author?.Jid?.FullJID;
                        // TODO : proper error handling
                        if (Id == null || To == null || From == null) return;
                        Logger = LoggingProvider.NewLogger($"Hextech.Xmpp.Elements.MessageElement.{Id}");
                        break;
                    case "active":
                        break;
                    case "body": 
                        Body = innerReader.ReadString();
                        Logger?.LogDebug($"{Body}");
                        break;
                    default:
                        Logger?.LogError($"Invalid message child '{innerReader.Name}'");
                        break;
                }
            }
        }
        Children = [.. list];
        return;
    }
}