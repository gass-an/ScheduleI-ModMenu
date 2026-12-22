namespace ScheduleI.ModMenu.Core;

internal sealed class SessionAccess
{
    private int clients;
    private bool confirmed;

    public bool IsCoop => clients > 1;
    public bool CanEdit => clients == 1 || (IsCoop && confirmed);

    public void Update(int hostClients, bool sameConnections)
    {
        if (clients != hostClients || !sameConnections) confirmed = false;
        clients = hostClients;
    }

    public void SetConsent(bool value) => confirmed = IsCoop && value;
}
