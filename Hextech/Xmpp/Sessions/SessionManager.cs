namespace Hextech.Xmpp;

public static class SessionManager
{
    public static Dictionary<string, SessionContainer> Sessions = [];


    public static void AddSession(XmppClient client)
    {
        if (client.Jid == null) return;
        Sessions.TryGetValue(client.Jid.FullJID, out var cont);
        var add = cont == null;
        cont ??=  new SessionContainer();
        cont.Clients.Add(client);

        if (add)
        {
            Sessions.Add(client.Jid.FullJID, cont);
        }
        
    }

    public static void RemoveSession(XmppClient client)
    {
        if (client.Jid == null) return;
        Sessions.TryGetValue(client.Jid.FullJID, out var cont);
        if (cont == null) return;
        cont.Clients.Remove(client);
    }

    public static XmppClient? GetClient(string jid)
    {
        Sessions.TryGetValue(jid, out var cont);
        if (cont == null || cont.Clients.Count == 0) return null;
        return cont.Clients[0];
    }
}