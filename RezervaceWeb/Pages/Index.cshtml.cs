using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RezervaceBL.DTO;
using RezervaceBL.Entities;
using RezervaceBL.Facade;

namespace RezervaceWeb.Pages;

public class IndexModel : PageModel
{
    private readonly BookingFacade _facade;

    public IndexModel(BookingFacade facade)
    {
        _facade = facade;
    }

    public List<Budova> Budovy { get; set; } = new();
    public List<Mistnost> VolneMistnosti { get; set; } = new();
    public List<KatalogSluzeb> KatalogSluzeb { get; set; } = new();
    public VysledekRezervaceDto? Vysledek { get; set; }
    public string? ChybovaZprava { get; set; }
    public bool HledaniProvedeno { get; set; }

    [BindProperty]
    public int BudovaId { get; set; } = 1;

    [BindProperty]
    public int MinimalniKapacita { get; set; } = 6;

    [BindProperty]
    public DateTime Datum { get; set; } = DateTime.Today.AddDays(1);

    [BindProperty]
    public string CasOd { get; set; } = "13:00";

    [BindProperty]
    public string CasDo { get; set; } = "15:00";

    [BindProperty]
    public int VybranaMistnostId { get; set; }

    [BindProperty]
    public string UcelSchuzky { get; set; } = string.Empty;

    [BindProperty]
    public string? PoznamkaProRecepci { get; set; }

    [BindProperty]
    public bool SimulovatSoubeh { get; set; }

    [BindProperty]
    public List<PozadavekSluzbyDto> SluzbyVstup { get; set; } = new();

    private Uzivatel? NactiPrihlaseneho()
    {
        int? userId = HttpContext.Session.GetInt32("UserId");
        return userId.HasValue ? _facade.NajdiUzivateleDleId(userId.Value) : null;
    }

    public IActionResult OnGet()
    {
        if (NactiPrihlaseneho() == null)
            return RedirectToPage("/Login");

        NacistVychoziData();
        SpustitVyhledani();
        return Page();
    }

    public IActionResult OnPostHledat()
    {
        if (NactiPrihlaseneho() == null)
            return RedirectToPage("/Login");

        NacistVychoziData();
        SpustitVyhledani();
        return Page();
    }

    public IActionResult OnPostRezervovat()
    {
        var user = NactiPrihlaseneho();
        if (user == null)
            return RedirectToPage("/Login");

        NacistVychoziData();
        try
        {
            var (od, doCas) = SestavInterval();
            Vysledek = _facade.VytvoritRezervaci(
                aktualniUzivatel: user,
                mistnostId: VybranaMistnostId,
                casOd: od,
                casDo: doCas,
                pocetOsob: MinimalniKapacita,
                ucelSchuzky: UcelSchuzky,
                pozadovaneSluzby: SluzbyVstup,
                poznamkaProRecepci: PoznamkaProRecepci,
                simulovatSoubeh: SimulovatSoubeh);
        }
        catch (Exception ex)
        {
            ChybovaZprava = ex.Message;
        }

        SpustitVyhledani();
        return Page();
    }

    public IActionResult OnPostPrevzitNahradu()
    {
        var user = NactiPrihlaseneho();
        if (user == null)
            return RedirectToPage("/Login");

        SimulovatSoubeh = false;
        NacistVychoziData();
        try
        {
            var (od, doCas) = SestavInterval();
            Vysledek = _facade.VytvoritRezervaci(
                aktualniUzivatel: user,
                mistnostId: VybranaMistnostId,
                casOd: od,
                casDo: doCas,
                pocetOsob: MinimalniKapacita,
                ucelSchuzky: UcelSchuzky,
                pozadovaneSluzby: SluzbyVstup,
                poznamkaProRecepci: PoznamkaProRecepci,
                simulovatSoubeh: false);
        }
        catch (Exception ex)
        {
            ChybovaZprava = ex.Message;
        }

        SpustitVyhledani();
        return Page();
    }

    public IActionResult OnPostUpravitNaMaximum()
    {
        var user = NactiPrihlaseneho();
        if (user == null)
            return RedirectToPage("/Login");

        NacistVychoziData();
        var katalog = KatalogSluzeb.ToDictionary(k => k.Id);

        foreach (var pol in SluzbyVstup)
        {
            if (katalog.TryGetValue(pol.KatalogSluzebId, out var kat) && pol.PocetKusu > kat.DostupnyPocetKusu)
            {
                pol.PocetKusu = kat.DostupnyPocetKusu;
            }
        }

        try
        {
            var (od, doCas) = SestavInterval();
            Vysledek = _facade.VytvoritRezervaci(
                aktualniUzivatel: user,
                mistnostId: VybranaMistnostId,
                casOd: od,
                casDo: doCas,
                pocetOsob: MinimalniKapacita,
                ucelSchuzky: UcelSchuzky,
                pozadovaneSluzby: SluzbyVstup,
                poznamkaProRecepci: PoznamkaProRecepci,
                simulovatSoubeh: false);
        }
        catch (Exception ex)
        {
            ChybovaZprava = ex.Message;
        }

        SpustitVyhledani();
        return Page();
    }

    private void NacistVychoziData()
    {
        Budovy = _facade.NacistBudovy();
        if (BudovaId == 0 && Budovy.Count > 0)
            BudovaId = Budovy[0].Id;

        KatalogSluzeb = _facade.NacistKatalogSluzeb(BudovaId);
    }

    private void SpustitVyhledani()
    {
        HledaniProvedeno = true;
        try
        {
            var (od, doCas) = SestavInterval();
            VolneMistnosti = _facade.NajitVolneMistnosti(BudovaId, MinimalniKapacita, od, doCas);
        }
        catch (Exception ex)
        {
            ChybovaZprava ??= ex.Message;
            VolneMistnosti = new List<Mistnost>();
        }
    }

    private (DateTime Od, DateTime Do) SestavInterval()
    {
        var tOd = TimeSpan.Parse(CasOd);
        var tDo = TimeSpan.Parse(CasDo);
        return (Datum.Date.Add(tOd), Datum.Date.Add(tDo));
    }
}
