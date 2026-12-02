using RezervaceBL.Facade;
using RezervaceBL.Interfaces;
using RezervaceBL.Patterns;
using RezervaceDAL.Factories;
using RezervaceDAL.Sql;

var builder = WebApplication.CreateBuilder(args);

string connString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? StorageConfig.DefaultConnectionString;
var (xmlPath, xsdPath) = StorageConfig.ResolveSharedDataPaths();

// Inicializace MS SQL databáze a výchozích dat při startu
DatabaseInitializer.EnsureCreatedAndSeeded(connString);

// Čisté Razor Pages (bez MVC controllerů) + Session pro přihlášeného uživatele
builder.Services.AddRazorPages();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Dependency Inversion: BL fasáda přijímá pouze rozhraní IDataStorageFactory a IRelocationStrategy
builder.Services.AddSingleton<IDataStorageFactory>(_ => new SqlStorageFactory(connString, xmlPath, xsdPath));
builder.Services.AddSingleton<IRelocationStrategy, SameBuildingStrategy>();
builder.Services.AddSingleton<BookingFacade>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.MapRazorPages();

app.Run();
