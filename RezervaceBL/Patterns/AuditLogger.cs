namespace RezervaceBL.Patterns;

/// <summary>
/// GoF Singleton: jediná sdílená instance pro generování čísel rezervací a auditní log.
/// </summary>
public sealed class AuditLogger
{
    private static readonly object SyncLock = new();
    private static AuditLogger? _instance;
    private int _lastNumber = 1000;
    private readonly List<string> _logs = new();

    private AuditLogger() { }

    public static AuditLogger GetInstance()
    {
        if (_instance == null)
        {
            lock (SyncLock)
            {
                _instance ??= new AuditLogger();
            }
        }
        return _instance;
    }

    public void InitializeLastNumber(int lastNumber)
    {
        lock (SyncLock)
        {
            if (lastNumber > _lastNumber)
                _lastNumber = lastNumber;
        }
    }

    public string GetNextReservationNumber()
    {
        lock (SyncLock)
        {
            _lastNumber++;
            string code = $"REZ-{DateTime.Now.Year}-{_lastNumber:D4}";
            Log($"Přiděleno nové číslo rezervace: {code}");
            return code;
        }
    }

    public void Log(string message)
    {
        lock (SyncLock)
        {
            string entry = $"[{DateTime.Now:HH:mm:ss}] [AUDIT] {message}";
            _logs.Add(entry);
        }
    }

    public IReadOnlyList<string> GetLogs()
    {
        lock (SyncLock)
        {
            return _logs.ToList().AsReadOnly();
        }
    }
}
