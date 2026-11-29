using System.Xml;
using Hextech.Xmpp.Elements;
using Hextech.Xmpp.Elements.Interfaces;

namespace Hextech.Xmpp.Query;

public class RegisterQuery : XmppElement, IReadableElement
{
    
    public string? Username { get; private set; }
    public string? Password { get; private set; }
    
    public void Read(XmlReader reader)
    {
        using (var inner = reader.ReadSubtree())
        {
            while (inner.Read())
            {
                if (inner.NodeType == XmlNodeType.EndElement) continue;

                switch (inner.Name)
                {
                    case "username":
                        Username = reader.ReadString();
                        break;
                    case "password":
                        Password = reader.ReadString();
                        break;
                }
            }
        }
    }
    
    
    
}