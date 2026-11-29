using Hextech.Xmpp.Elements.Interfaces;

namespace Hextech.Xmpp.Elements.Features;

public class SessionFeature : XmppFeature, IWritableElement
{
    public void Write(StreamWriter writer)
    {
        writer.Write("<session xmlns='urn:ietf:params:xml:ns:xmpp-session'/>");
    }
}