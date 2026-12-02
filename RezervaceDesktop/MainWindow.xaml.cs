using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RezervaceBL.DTO;
using RezervaceBL.Entities;
using RezervaceBL.Facade;

namespace RezervaceDesktop;

public partial class MainWindow : Window
{
    private readonly BookingFacade _facade;
    private readonly Uzivatel _aktualniUzivatel;

    public MainWindow(BookingFacade facade, Uzivatel aktualniUzivatel, string xmlPath)
    {
        InitializeComponent();
        _facade = facade;
        _aktualniUzivatel = aktualniUzivatel;

        LblUser.Text = $"Přihlášen: {_aktualniUzivatel.Jmeno} ({_aktualniUzivatel.Role})";
        LblXmlPath.Text = xmlPath;

        var zitra = DateTime.Today.AddDays(1);
        TxtOdstavkaOd.Text = zitra.AddHours(8).ToString("dd.MM.yyyy HH:mm");
        TxtOdstavkaDo.Text = zitra.AddHours(18).ToString("dd.MM.yyyy HH:mm");

        NacistData();
    }

    private void NacistData()
    {
        try
        {
            var fronta = _facade.NacistCekajiciSluzby(_aktualniUzivatel);
            GridFronta.ItemsSource = fronta;
            BtnNavServices.Content = $"Schvalování služeb ({fronta.Count})";

            var xmlSklad = _facade.NacistKatalogSluzeb();
            GridXmlSklad.ItemsSource = xmlSklad;

            if (fronta.Count > 0)
            {
                GridFronta.SelectedIndex = 0;
            }
            else
            {
                GridPolozky.ItemsSource = null;
                LblPoznamka.Text = "Žádné čekající objednávky doplňkových služeb.";
                BtnApprove.IsEnabled = false;
                BtnReject.IsEnabled = false;
            }

            var mistnosti = _facade.NacistStavMistnosti();
            GridMistnosti.ItemsSource = mistnosti;
            if (mistnosti.Count > 0 && GridMistnosti.SelectedItem == null)
                GridMistnosti.SelectedIndex = 0;

            var zavady = _facade.NacistOtevreneZavady();
            GridZavady.ItemsSource = zavady;
            BtnNavServiceMode.Content = $"Servisní režim a závady ({zavady.Count})";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Chyba při načítání dat:\n{ex.Message}", "Chyba",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnNavServices_Click(object sender, RoutedEventArgs e)
    {
        PanelServices.Visibility = Visibility.Visible;
        PanelServiceMode.Visibility = Visibility.Collapsed;
        SetNavActive(BtnNavServices, BtnNavServiceMode);
    }

    private void BtnNavServiceMode_Click(object sender, RoutedEventArgs e)
    {
        PanelServices.Visibility = Visibility.Collapsed;
        PanelServiceMode.Visibility = Visibility.Visible;
        SetNavActive(BtnNavServiceMode, BtnNavServices);
        NacistData();
    }

    private static void SetNavActive(Button active, Button inactive)
    {
        active.Background = Brushes.White;
        active.Foreground = new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0xD8));
        active.BorderBrush = new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0xD8));
        active.BorderThickness = new Thickness(2);
        active.FontWeight = FontWeights.Bold;

        inactive.Background = new SolidColorBrush(Color.FromRgb(0xF8, 0xFA, 0xFC));
        inactive.Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x3A, 0x5F));
        inactive.BorderBrush = new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8));
        inactive.BorderThickness = new Thickness(1);
        inactive.FontWeight = FontWeights.SemiBold;
    }

    private void GridFronta_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GridFronta.SelectedItem is RezervaceDetailDto vybrana)
        {
            GridPolozky.ItemsSource = vybrana.Polozky;
            LblPoznamka.Text = string.IsNullOrWhiteSpace(vybrana.PoznamkaOrganizatora)
                ? "Poznámka organizátora: (bez poznámky)"
                : $"Poznámka organizátora: „{vybrana.PoznamkaOrganizatora}“";
            BtnApprove.IsEnabled = true;
            BtnReject.IsEnabled = true;
        }
        else
        {
            GridPolozky.ItemsSource = null;
            BtnApprove.IsEnabled = false;
            BtnReject.IsEnabled = false;
        }
    }

    private void BtnRefresh_Click(object sender, RoutedEventArgs e) => NacistData();

    private void BtnApprove_Click(object sender, RoutedEventArgs e)
    {
        if (GridFronta.SelectedItem is not RezervaceDetailDto vybrana)
            return;

        try
        {
            _facade.SchvalitSluzby(_aktualniUzivatel, vybrana.RezervaceId);
            MessageBox.Show(
                $"Doplňkové služby k rezervaci {vybrana.CisloRezervace} byly schváleny.\n" +
                $"Položky byly odečteny ze skladu.",
                "Služby schváleny", MessageBoxButton.OK, MessageBoxImage.Information);
            NacistData();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Nelze schválit služby:\n{ex.Message}", "Chyba schválení",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void BtnReject_Click(object sender, RoutedEventArgs e)
    {
        if (GridFronta.SelectedItem is not RezervaceDetailDto vybrana)
            return;

        var dialog = new RejectDialog(vybrana.CisloRezervace) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            try
            {
                _facade.ZamitnoutSluzby(_aktualniUzivatel, vybrana.RezervaceId, dialog.DuvodZamitnuti);
                MessageBox.Show(
                    $"Doplňkové služby k rezervaci {vybrana.CisloRezervace} byly zamítnuty.\n" +
                    $"Samotná rezervace místnosti {vybrana.KodMistnosti} zůstává nadále ve stavu POTVRZENA.",
                    "Služby zamítnuty", MessageBoxButton.OK, MessageBoxImage.Information);
                NacistData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Nelze zamítnout služby:\n{ex.Message}", "Chyba zamítnutí",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void BtnActivateService_Click(object sender, RoutedEventArgs e)
    {
        if (GridMistnosti.SelectedItem is not MistnostPanelDto vybrana)
        {
            MessageBox.Show("Nejprve vyberte místnost v tabulce.", "Chybí výběr",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!DateTime.TryParseExact(TxtOdstavkaOd.Text.Trim(), "dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var od) ||
            !DateTime.TryParseExact(TxtOdstavkaDo.Text.Trim(), "dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var doCas))
        {
            MessageBox.Show("Zadejte prosím platný datum a čas ve formátu dd.MM.yyyy HH:mm.", "Neplatný formát",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var vysledek = _facade.AktivovatServisniRezim(
                _aktualniUzivatel,
                vybrana.Mistnost.Id,
                od,
                doCas,
                TxtDuvodOdstavky.Text);

            if (vysledek.VyzadujePotvrzeniRelokace && vysledek.ProbihajiciRezervace != null)
            {
                string dotaz = vysledek.Zprava + "\n\n" +
                    (vysledek.NavrzenaNahradniMistnost != null
                        ? "Chcete potvrdit okamžitou relokaci této schůzky do navržené náhradní místnosti a zrušit zbylé budoucí rezervace?"
                        : "V budově není volná náhradní místnost. Chcete i přesto všechny zasažené rezervace zrušit s vydáním prioritního tokenu?");

                var odpoved = MessageBox.Show(dotaz, "Varování: Aktivní / VIP rezervace v místnosti",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (odpoved != MessageBoxResult.Yes)
                    return;

                vysledek = _facade.AktivovatServisniRezim(
                    _aktualniUzivatel,
                    vybrana.Mistnost.Id,
                    od,
                    doCas,
                    TxtDuvodOdstavky.Text,
                    potvrditRelokaciProbihajici: true,
                    nahradniMistnostId: vysledek.NavrzenaNahradniMistnost?.Id);
            }

            string tokenyInfo = vysledek.VydaneTokeny.Count > 0
                ? "\n\nVydané prioritní tokeny pro dotčené organizátory:\n- " + string.Join("\n- ", vysledek.VydaneTokeny)
                : string.Empty;

            MessageBox.Show(vysledek.Zprava + tokenyInfo, "Servisní režim aktivován",
                MessageBoxButton.OK, MessageBoxImage.Information);
            NacistData();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Chyba při aktivaci servisního režimu:\n{ex.Message}", "Chyba",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnReleaseService_Click(object sender, RoutedEventArgs e)
    {
        if (GridMistnosti.SelectedItem is not MistnostPanelDto vybrana)
            return;

        try
        {
            _facade.UkoncitServisniRezim(_aktualniUzivatel, vybrana.Mistnost.Id);
            MessageBox.Show($"Místnost {vybrana.Mistnost.KodMistnosti} byla vrácena do běžného provozu (VOLNA).",
                "Místnost uvolněna", MessageBoxButton.OK, MessageBoxImage.Information);
            NacistData();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Chyba:\n{ex.Message}", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnResolveFault_Click(object sender, RoutedEventArgs e)
    {
        if (GridZavady.SelectedItem is not TechnickaZavada zavada)
        {
            MessageBox.Show("Vyberte závadu, kterou chcete označit jako vyřešenou.", "Chybí výběr",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            _facade.VyresitTechnickouZavadu(_aktualniUzivatel, zavada.Id, zavada.MistnostId);
            MessageBox.Show($"Závada v místnosti {zavada.KodMistnosti} byla označena jako vyřešená.",
                "Závada vyřešena", MessageBoxButton.OK, MessageBoxImage.Information);
            NacistData();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Chyba:\n{ex.Message}", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
