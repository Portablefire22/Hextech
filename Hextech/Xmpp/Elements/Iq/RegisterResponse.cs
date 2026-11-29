using Hextech.Xmpp.Elements.Interfaces;

namespace Hextech.Xmpp.Elements.Iq;

public class RegisterResponse : XmppElement, IWritableElement
{
    public void Write(StreamWriter writer)
    {
        writer.Write("<instructions>Choose a username and password.</instructions>"
            + "<username/><password/>");
    }
}