using System.Globalization;
using System.Xml.Linq;
using RezervaceBL.Entities;
using RezervaceBL.Interfaces;

namespace RezervaceDAL.Xml;

/// <summary>
/// Data Mapper pro sekundární XML úložiště (KatalogSluzeb.xml validovaný přes KatalogSluzeb.xsd).
/// </summary>
public class XmlKatalogSluzebMapper : IKatalogSluzebMapper
{
    private readonly XmlStorageContext _xmlContext;

    public XmlKatalogSluzebMapper(XmlStorageContext xmlContext)
    {
        _xmlContext = xmlContext ?? throw new ArgumentNullException(nameof(xmlContext));
    }

    public List<KatalogSluzeb> NacistKatalog(int? budovaId = null)
    {
        var doc = _xmlContext.LoadDocument();
        var query = doc.Root?
            .Elements("Sluzba")
            .Select(MapElement) ?? Enumerable.Empty<KatalogSluzeb>();

        if (budovaId.HasValue)
            query = query.Where(s => s.BudovaId == budovaId.Value);

        return query.OrderBy(s => s.Id).ToList();
    }

    public KatalogSluzeb? NajitDleId(int id)
    {
        var doc = _xmlContext.LoadDocument();
        var el = doc.Root?
            .Elements("Sluzba")
            .FirstOrDefault(e => (int?)e.Attribute("Id") == id);

        return el == null ? null : MapElement(el);
    }

    public void AktualizovatSklad(KatalogSluzeb sluzba)
    {
        var doc = _xmlContext.LoadDocument();
        var el = doc.Root?
            .Elements("Sluzba")
            .FirstOrDefault(e => (int?)e.Attribute("Id") == sluzba.Id)
            ?? throw new InvalidOperationException($"Služba ID {sluzba.Id} nebyla v XML katalogu nalezena.");

        var pocetEl = el.Element("DostupnyPocetKusu")
            ?? throw new InvalidOperationException("Chybí element DostupnyPocetKusu v XML.");

        pocetEl.Value = sluzba.DostupnyPocetKusu.ToString(CultureInfo.InvariantCulture);
        _xmlContext.SaveDocument(doc);
    }

    private static KatalogSluzeb MapElement(XElement el)
    {
        return new KatalogSluzeb
        {
            Id = int.Parse(el.Attribute("Id")!.Value, CultureInfo.InvariantCulture),
            BudovaId = int.Parse(el.Element("BudovaId")!.Value, CultureInfo.InvariantCulture),
            Nazev = el.Element("Nazev")!.Value,
            Kategorie = el.Element("Kategorie")!.Value,
            JednotkovaCena = decimal.Parse(el.Element("JednotkovaCena")!.Value, CultureInfo.InvariantCulture),
            DostupnyPocetKusu = int.Parse(el.Element("DostupnyPocetKusu")!.Value, CultureInfo.InvariantCulture)
        };
    }
}
