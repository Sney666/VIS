using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RezervaceBL.DTO;
using RezervaceBL.Entities;
using RezervaceBL.Facade;
using RezervaceBL.Security;

namespace RezervaceWeb.Pages;

public class PanelModel : PageModel
{
    private readonly BookingFacade _facade;

    public PanelModel(BookingFacade facade)
    {
        _facade = facade;
    }

    public List<MistnostPanelDto> VsechnyMistnosti { get; set; } = new();
    public MistnostPanelDto? VybranaMistnost { get; set; }
    public VysledekUkliduDto? Vysledek { get; set; }
    public string? ChybovaZprava { get; set; }

    [BindProperty]
    public int MistnostId { get; set; }

    [BindProperty]
    public string? PoznamkaUklidu { get; set; }

    [BindProperty]
    public string KategorieZavady { get; set; } = "IT technika";

    [BindProperty]
    public string PopisZavady { get; set; } = string.Empty;

    [BindProperty]
    public bool OmezujeProvoz { get; set; } = true;

    private Uzivatel? NactiPrihlaseneho()
    {
        int? userId = HttpContext.Session.GetInt32("UserId");
        return userId.HasValue ? _facade.NajdiUzivateleDleId(userId.Value) : null;
    }

    public IActionResult OnGet(int? mistnostId)
    {
        var user = NactiPrihlaseneho();
        if (user == null)
            return RedirectToPage("/Login");

        try
        {
            AuthorizationService.EnsureCanConfirmCleaning(user);
            NacistMistnosti(mistnostId);
        }
        catch (Exception ex)
        {
            ChybovaZprava = ex.Message;
        }
        return Page();
    }

    public IActionResult OnPostPotvrditUklid()
    {
        var user = NactiPrihlaseneho();
        if (user == null)
            return RedirectToPage("/Login");

        try
        {
            Vysledek = _facade.PotvrditUklid(user, MistnostId, PoznamkaUklidu);
        }
        catch (Exception ex)
        {
            ChybovaZprava = ex.Message;
        }

        NacistMistnosti(MistnostId);
        return Page();
    }

    public IActionResult OnPostNahlasitZavadu()
    {
        var user = NactiPrihlaseneho();
        if (user == null)
            return RedirectToPage("/Login");

        try
        {
            Vysledek = _facade.DokoncitUklidSZavadou(user, MistnostId, KategorieZavady, PopisZavady, OmezujeProvoz);
            PopisZavady = string.Empty;
        }
        catch (Exception ex)
        {
            ChybovaZprava = ex.Message;
        }

        NacistMistnosti(MistnostId);
        return Page();
    }

    private void NacistMistnosti(int? mistnostId)
    {
        VsechnyMistnosti = _facade.NacistStavMistnosti();
        if (VsechnyMistnosti.Count == 0)
            return;

        VybranaMistnost = mistnostId.HasValue
            ? VsechnyMistnosti.FirstOrDefault(m => m.Mistnost.Id == mistnostId.Value) ?? VsechnyMistnosti[0]
            : VsechnyMistnosti[0];

        MistnostId = VybranaMistnost.Mistnost.Id;
    }
}
