using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RezervaceBL.DTO;
using RezervaceBL.Facade;

namespace RezervaceWeb.Pages;

public class MojeRezervaceModel : PageModel
{
    private readonly BookingFacade _facade;

    public MojeRezervaceModel(BookingFacade facade)
    {
        _facade = facade;
    }

    public List<RezervaceDetailDto> Rezervace { get; set; } = new();

    public IActionResult OnGet()
    {
        int? userId = HttpContext.Session.GetInt32("UserId");
        if (!userId.HasValue)
            return RedirectToPage("/Login");

        var user = _facade.NajdiUzivateleDleId(userId.Value);
        if (user == null)
            return RedirectToPage("/Login");

        Rezervace = _facade.NacistRezervaceUzivatele(user);
        return Page();
    }
}
