using Hextech.Xmpp.Elements.Interfaces;

namespace Hextech.Xmpp.Elements.Features;

public class XmppBind : XmppFeature, IWritableElement
{
    public IWritableElement? Child { get; set; }
    
    public XmppBind(IWritableElement? child = null) : base()
    {
        Child = child;
    }

    public void Write(StreamWriter writer)
    {
        var str = "<bind xmlns='urn:ietf:params:xml:ns:xmpp-bind'";
        if (Child != null)
        {
            str += ">";
            writer.Write(str);
            Child.Write(writer);
            writer.Write("</bind>");
        }
        else
        {
            str += "/>";
            writer.Write(str);
        }
    }
}