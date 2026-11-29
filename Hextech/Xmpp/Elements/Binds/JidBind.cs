using Hextech.Xmpp.Elements.Interfaces;

namespace Hextech.Xmpp.Elements.Binds;

public class JidBind : XmppElement, IWritableElement
{
    public JidBind(Jid jid, Guid id)
    {
        Jid = jid;
        Id = id.ToString();
    }

    public JidBind(Jid jid, string id)
    {
        Jid = jid;
        Id = id;
    }

    public Jid Jid { get; private set; }
    public string Id { get; private set; }
    
    
    public void Write(StreamWriter writer)
    {
        var str = "<jid>" +
                  $"{Jid.FullJID}/{Id}"
                  + "</jid>";
        writer.Write(str);
    }
}