using System.Diagnostics;
using Hextech.Xmpp.Elements.Features;
using Hextech.Xmpp.Elements.Interfaces;

namespace Hextech.Xmpp.Elements.Iq;

public class IqElement : IWritableElement
{
    public IWritableElement? Child { get; set; }
    
    public string Id { get; set; }
    public IqType Type { get; set; }
   
    public string? From { get; set; }
    
    public IqElement(IqType type, IWritableElement? element, string?  id = null, string? from = null)
    {
        Child = element;
        Type = type;
        From = from;
        Id = id ?? Guid.NewGuid().ToString();
    }

    public void Write(StreamWriter writer)
    {
        writer.AutoFlush = false;
        var str = $"<iq id='{Id}' type='{IqTypeToString(Type)}'";
        
        if (From != null) str += $" from='{From}'";
        
        if (Child != null)
        {
            str += ">";
            writer.Write(str);
            Child.Write(writer);
            writer.Write("</iq>");
        }
        else
        {
            str += "/>";
            writer.Write(str);
        }

        writer.Flush();
        writer.AutoFlush = true;
    }

    private string IqTypeToString(IqType type)
    {
        return type switch
        {
            IqType.IqGet => "get",
            IqType.IqSet => "set",
            IqType.IqResult => "result",
            IqType.IqError => "error",
            _ => throw new UnreachableException($"Invalid IqType '{type}'")
        };
    }
}

public enum IqType
{
    IqGet,
    IqSet,
    IqResult,
    IqError
}