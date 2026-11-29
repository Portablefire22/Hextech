namespace Hextech.Xmpp.Query;

public class XmppIdentity
{
    public XmppIdentity(XmppIdentityCategory category, XmppIdentityType type, string name)
    {
        Category = category;
        Type = type;
        Name = name;
    }

    public XmppIdentityCategory Category { get; }
    public XmppIdentityType Type { get; }
    public string Name { get; }
}