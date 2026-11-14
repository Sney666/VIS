using System;
using System.Collections.Generic;

namespace RezervaceMistnosti
{
    public sealed class AuditLogger
    {
        private static AuditLogger? _instance;
        private int _lastNumber = 1000;
        private readonly List<string> _logs = new List<string>();

        private AuditLogger() { }

        public static AuditLogger GetInstance()
        {
            if (_instance == null)
            {
                _instance = new AuditLogger();
            }
            return _instance;
        }

        public string GetNextReservationNumber()
        {
            _lastNumber++;
            string code = $"REZ-2026-{_lastNumber}";
            Log($"Přiděleno nové číslo rezervace: {code}");
            return code;
        }

        public void Log(string message)
        {
            string entry = $"[{DateTime.Now:HH:mm:ss}] [AUDIT] {message}";
            _logs.Add(entry);
            Console.WriteLine(entry);
        }

        public IReadOnlyList<string> GetLogs() => _logs.AsReadOnly();
    }
}