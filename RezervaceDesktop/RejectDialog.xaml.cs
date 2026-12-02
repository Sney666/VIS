using System.Windows;

namespace RezervaceDesktop;

public partial class RejectDialog : Window
{
    public string DuvodZamitnuti { get; private set; } = string.Empty;

    public RejectDialog(string cisloRezervace)
    {
        InitializeComponent();
        LblHeader.Text = $"Zamítnutí služeb k rezervaci {cisloRezervace}";
    }

    private void BtnConfirm_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtReason.Text))
        {
            MessageBox.Show("Musíte vyplnit důvod zamítnutí služeb.", "Povinný údaj",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        DuvodZamitnuti = TxtReason.Text.Trim();
        DialogResult = true;
        Close();
    }
}
