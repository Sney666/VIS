using System;

namespace RezervaceMistnosti
{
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
                Console.WriteLine($"[EmailNotifier] Odesílám e-mail: Rezervace {r.CisloRezervace} (místnost ID {r.MistnostId}) byla potvrzena.");
            }
            else if (r.Stav == "ZRUSENO_SERVISEM")
            {
                Console.WriteLine($"[EmailNotifier] URGENTNÍ E-MAIL: Rezervace {r.CisloRezervace} zrušena kvůli servisu! Prioritní token pro náhradu: {r.PrioritniToken}");
            }
        }
    }

    public class PanelLedController : IReservationObserver
    {
        public void Update(Rezervace r)
        {
            if (r.Stav == "POTVRZENA")
            {
                Console.WriteLine($"[PanelLedController] Dotykový panel u místnosti ID {r.MistnostId}: LED přepnuta na ČERVENOU (Rezervováno - {r.CisloRezervace}).");
            }
            else if (r.Stav == "ZRUSENO_SERVISEM")
            {
                Console.WriteLine($"[PanelLedController] Dotykový panel u místnosti ID {r.MistnostId}: LED přepnuta na ORANŽOVOU (Servisní odstávka).");
            }
        }
    }
}