using RezervaceBL.Interfaces;
using RezervaceDAL.Sql;
using RezervaceDAL.Xml;

namespace RezervaceDAL.Factories;

public static class StorageConfig
{
    public const string DefaultConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=DB_RezervaceMistnosti;Trusted_Connection=True;TrustServerCertificate=True;";

    public static (string XmlPath, string XsdPath) ResolveSharedDataPaths()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            string candidateXml = Path.Combine(dir.FullName, "Data", "KatalogSluzeb.xml");
            if (File.Exists(candidateXml))
            {
                return (candidateXml, Path.Combine(dir.FullName, "Data", "KatalogSluzeb.xsd"));
            }
            dir = dir.Parent;
        }

        string fallbackDir = Path.Combine(AppContext.BaseDirectory, "Data");
        return (
            Path.Combine(fallbackDir, "KatalogSluzeb.xml"),
            Path.Combine(fallbackDir, "KatalogSluzeb.xsd")
        );
    }
}

/// <summary>
/// GoF Abstract Factory: vytváří MS SQL UnitOfWork a XML mapper pro KatalogSluzeb.
/// </summary>
public class SqlStorageFactory : IDataStorageFactory
{
    private readonly string _connectionString;
    private readonly string _xmlPath;
    private readonly string _xsdPath;

    public SqlStorageFactory(string connectionString, string xmlPath, string xsdPath)
    {
        _connectionString = connectionString;
        _xmlPath = xmlPath;
        _xsdPath = xsdPath;
    }

    public IUnitOfWork CreateUnitOfWork() => new UnitOfWork(_connectionString);

    public IKatalogSluzebMapper CreateKatalogSluzebMapper()
        => new XmlKatalogSluzebMapper(new XmlStorageContext(_xmlPath, _xsdPath));
}
