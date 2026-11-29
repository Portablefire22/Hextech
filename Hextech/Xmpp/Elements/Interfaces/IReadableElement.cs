using System.Xml;

namespace Hextech.Xmpp.Elements.Interfaces;

public interface IReadableElement
{
    public void Read(XmlReader reader);
}