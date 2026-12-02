using System.Windows;
using RezervaceBL.Entities;
using RezervaceBL.Facade;
using RezervaceBL.Security;

namespace RezervaceDesktop;

public partial class LoginWindow : Window
{
    private readonly BookingFacade _facade;
    public Uzivatel? PrihlasenyUzivatel { get; private set; }

    public LoginWindow(BookingFacade facade)
    {
        InitializeComponent();
        _facade = facade;
        PwdPassword.Password = "recepce123";
    }

    private void BtnLogin_Click(object sender, RoutedEventArgs e)
    {
        LblError.Visibility = Visibility.Collapsed;
        var user = _facade.Prihlasit(TxtUsername.Text, PwdPassword.Password);
        if (user == null)
        {
            LblError.Text = "Neplatné uživatelské jméno nebo heslo.";
            LblError.Visibility = Visibility.Visible;
            return;
        }

        try
        {
            AuthorizationService.EnsureCanApproveServices(user);
            PrihlasenyUzivatel = user;
            DialogResult = true;
            Close();
        }
        catch (UnauthorizedAccessException ex)
        {
            LblError.Text = ex.Message;
            LblError.Visibility = Visibility.Visible;
        }
    }
}
