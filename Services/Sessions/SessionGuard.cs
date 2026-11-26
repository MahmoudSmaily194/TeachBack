namespace TeachBack.Services.Sessions;

public static class SessionGuard
{
    public static void EnsureActive(Session session)
    {
        switch (session.State)
        {
            case SessionState.Paused: throw AppErrors.SessionPaused();
            case SessionState.Ended: throw AppErrors.SessionEnded();
        }
    }
}