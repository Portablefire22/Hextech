namespace Hextech.Xmpp;

public class SessionContainer
{
    public Jid Jid { get; }
    public List<XmppClient> Clients { get; } = [];
}