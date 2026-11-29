using Hextech.Xmpp.Elements.Interfaces;

namespace Hextech.Xmpp.Elements.Iq;

public class QueryElement : IWritableElement
{
    public QueryElement(string ns, IWritableElement[] children)
    {
        Ns = ns;
        Children = children;
    }

    public QueryElement(string ns) : this(ns, []) { }

    
    public string Ns { get; set; }
    public IWritableElement[] Children { get; set; }
    
    public void Write(StreamWriter writer)
    {
        writer.Write($"<query xmlns='{Ns}' ver='ver7'>");
        foreach (var child in Children)
        {
            child.Write(writer);
        }
        writer.Write("</query>");
    }
}