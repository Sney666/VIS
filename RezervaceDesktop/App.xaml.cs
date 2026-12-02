using System.Windows;
using RezervaceBL.Facade;
using RezervaceBL.Patterns;
using RezervaceDAL.Factories;
using RezervaceDAL.Sql;

namespace RezervaceDesktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            string connString = StorageConfig.DefaultConnectionString;
            var (xmlPath, xsdPath) = StorageConfig.ResolveSharedDataPaths();

            DatabaseInitializer.EnsureCreatedAndSeeded(connString);

            var factory = new SqlStorageFactory(connString, xmlPath, xsdPath);
            var facade = new BookingFacade(factory, new SameBuildingStrategy());

            var login = new LoginWindow(facade);
            if (login.ShowDialog() == true && login.PrihlasenyUzivatel != null)
            {
                var main = new MainWindow(facade, login.PrihlasenyUzivatel, xmlPath);
                MainWindow = main;
                ShutdownMode = ShutdownMode.OnMainWindowClose;
                main.Show();
            }
            else
            {
                Shutdown();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Chyba při spuštění aplikace:\n{ex.Message}", "Chyba inicializace",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }
}
