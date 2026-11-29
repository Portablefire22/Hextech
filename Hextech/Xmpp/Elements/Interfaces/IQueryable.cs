using Hextech.Xmpp.Elements.Features;
using Hextech.Xmpp.Query;

namespace Hextech.Xmpp.Elements.Interfaces;

public abstract class Queryable
{
   
   public XmppIdentity[] Identities { get; }
   public XmppFeature[]  Features { get; }

   public virtual QueriedInfo GetInfo()
   {
      throw new NotImplementedException();
   }

   public virtual QueriedItems GetItems()
   {
      throw new NotImplementedException();
   }
}
