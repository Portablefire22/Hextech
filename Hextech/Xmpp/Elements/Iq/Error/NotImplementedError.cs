using Hextech.Xmpp.Elements.Interfaces;

namespace Hextech.Xmpp.Elements.Iq.Error;

public class NotImplementedError : IWritableElement
{
    public void Write(StreamWriter writer)
    {
        writer.Write("<feature-not-implemented/>");
    }
}