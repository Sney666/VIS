using RezervaceBL.Entities;

namespace RezervaceBL.Patterns;

public interface IReservationObserver
{
    void Update(Rezervace rezervace);
}

public class EmailNotifier : IReservationObserver
{
    public void Update(Rezervace r)
    {
        if (r.Stav == "POTVRZENA")
        {
            AuditLogger.GetInstance().Log(
                $"[EmailNotifier] Odeslán potvrzovací e-mail k rezervaci {r.CisloRezervace} (místnost ID {r.MistnostId}).");
        }
        else if (r.Stav == "ZRUSENO_SERVISEM")
        {
            AuditLogger.GetInstance().Log(
                $"[EmailNotifier] Odeslán urgentní e-mail k rezervaci {r.CisloRezervace} (prioritní token: {r.PrioritniToken}).");
        }
    }
}

public class PanelLedController : IReservationObserver
{
    public void Update(Rezervace r)
    {
        if (r.Stav == "POTVRZENA")
        {
            AuditLogger.GetInstance().Log(
                $"[PanelLedController] Panel u místnosti ID {r.MistnostId}: LED ČERVENÁ ({r.CisloRezervace}).");
        }
        else if (r.Stav == "ZRUSENO_SERVISEM")
        {
            AuditLogger.GetInstance().Log(
                $"[PanelLedController] Panel u místnosti ID {r.MistnostId}: LED ORANŽOVÁ (servis).");
        }
    }
}
