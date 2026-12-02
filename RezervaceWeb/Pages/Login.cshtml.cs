using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RezervaceBL.Facade;

namespace RezervaceWeb.Pages;

public class LoginModel : PageModel
{
    private readonly BookingFacade _facade;

    public LoginModel(BookingFacade facade)
    {
        _facade = facade;
    }

    [BindProperty]
    public string Username { get; set; } = "jana";

    [BindProperty]
    public string Password { get; set; } = string.Empty;

    public string? Chyba { get; set; }

    public void OnGet() { }

    public IActionResult OnGetLogout()
    {
        HttpContext.Session.Clear();
        return RedirectToPage("/Login");
    }

    public IActionResult OnPost()
    {
        var user = _facade.Prihlasit(Username, Password);
        if (user == null)
        {
            Chyba = "Neplatné uživatelské jméno nebo heslo.";
            return Page();
        }

        HttpContext.Session.SetInt32("UserId", user.Id);
        HttpContext.Session.SetString("UserFullName", user.Jmeno);
        HttpContext.Session.SetString("UserRole", user.Role.ToString());
        return user.Role == RezervaceBL.Entities.RoleUzivatele.PracovnikUdrzby
            ? RedirectToPage("/Panel")
            : RedirectToPage("/Index");
    }
}
