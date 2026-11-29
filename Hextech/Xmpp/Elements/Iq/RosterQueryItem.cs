using Hextech.Xmpp.Elements.Interfaces;

namespace Hextech.Xmpp.Elements.Iq;

public class RosterQueryItem : IWritableElement
{
    public RosterQueryItem(string jid)
    {
        Jid = jid;
    }

    public string Jid { get; set; }
    
    public void Write(StreamWriter writer)
    {
        writer.Write($"<item jid='{Jid}'/>");
    }
}