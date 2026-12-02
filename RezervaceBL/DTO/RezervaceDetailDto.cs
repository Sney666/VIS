using RezervaceBL.Entities;

namespace RezervaceBL.DTO;

public class RezervaceDetailDto
{
    public int RezervaceId { get; set; }
    public string CisloRezervace { get; set; } = string.Empty;
    public int BudovaId { get; set; }
    public string NazevBudovy { get; set; } = string.Empty;
    public string KodMistnosti { get; set; } = string.Empty;
    public string NazevMistnosti { get; set; } = string.Empty;
    public string JmenoOrganizatora { get; set; } = string.Empty;
    public string EmailOrganizatora { get; set; } = string.Empty;
    public DateTime CasOd { get; set; }
    public DateTime CasDo { get; set; }
    public int PocetOsob { get; set; }
    public string UcelSchuzky { get; set; } = string.Empty;
    public string StavRezervace { get; set; } = string.Empty;
    public bool JeVip { get; set; }
    public string? PrioritniToken { get; set; }
    public string StavSluzeb { get; set; } = "BEZ_SLUZEB";
    public int PocetPolozek { get; set; }
    public decimal CelkovaCenaSluzeb { get; set; }
    public string? PoznamkaOrganizatora { get; set; }
    public string? KomentarRecepce { get; set; }
    public List<PolozkaSluzbyDetailDto> Polozky { get; set; } = new();

    public string TerminText => $"{CasOd:dd.MM.yyyy HH:mm}–{CasDo:HH:mm}";
}

public class PolozkaSluzbyDetailDto
{
    public int PolozkaId { get; set; }
    public int KatalogSluzebId { get; set; }
    public string NazevSluzby { get; set; } = string.Empty;
    public int PocetKusu { get; set; }
    public decimal JednotkovaCena { get; set; }
    public decimal CelkovaCena { get; set; }
    public string StavSchvaleni { get; set; } = string.Empty;
    public int AktualneNaSklade { get; set; }
    public bool SkladDostupny => AktualneNaSklade >= PocetKusu;
}

public class PozadavekSluzbyDto
{
    public int KatalogSluzebId { get; set; }
    public int PocetKusu { get; set; }
}

public class ChybaKapacitySluzbyDto
{
    public int KatalogSluzebId { get; set; }
    public string NazevSluzby { get; set; } = string.Empty;
    public int PozadovanoKusu { get; set; }
    public int DostupneMaximum { get; set; }
    public decimal JednotkovaCena { get; set; }
}

public class VysledekRezervaceDto
{
    public bool Uspech { get; set; }
    public bool KolizeSoubehu { get; set; }
    public bool ChybaKapacitySluzeb { get; set; }
    public string Zprava { get; set; } = string.Empty;
    public Rezervace? UlozenaRezervace { get; set; }

    // Alternativní průběh UC 03 (souběh požadavků)
    public Mistnost? PuvodniMistnost { get; set; }
    public Mistnost? NahradniMistnost { get; set; }
    public DateTime? NahradniCasOd { get; set; }
    public DateTime? NahradniCasDo { get; set; }

    // Alternativní průběh UC 04 (překročení limitu skladu)
    public List<ChybaKapacitySluzbyDto> ChybySluzeb { get; set; } = new();
}

// ==================== DTO PRO UC 12 (SERVISNÍ REŽIM A RELOKACE) ====================

public class VysledekServisuDto
{
    public bool Uspech { get; set; }
    public bool VyzadujePotvrzeniRelokace { get; set; }
    public string Zprava { get; set; } = string.Empty;
    public Rezervace? ProbihajiciRezervace { get; set; }
    public Mistnost? NavrzenaNahradniMistnost { get; set; }
    public int PocetZrusenych { get; set; }
    public int PocetPresunutych { get; set; }
    public List<string> VydaneTokeny { get; set; } = new();
}

// ==================== DTO PRO UC 17 (PANEL ÚKLIDU A ÚDRŽBY) ====================

public class MistnostPanelDto
{
    public Mistnost Mistnost { get; set; } = new();
    public List<TechnickaZavada> OtevreneZavady { get; set; } = new();
    public List<DenikUdrzby> PosledniUklidy { get; set; } = new();
    public bool MaBlokujiciZavadu => OtevreneZavady.Any(z => z.OmezujeProvoz && z.StavZavady == "NAHLASENA");
    public string PosledniUklidText => Mistnost.PosledniUklidCas.HasValue
        ? Mistnost.PosledniUklidCas.Value.ToString("dd.MM.yyyy HH:mm")
        : "Dosud nezaznamenáno";
}

public class VysledekUkliduDto
{
    public bool Uspech { get; set; }
    public string BarvaIndikatoru { get; set; } = "ZELENA"; // ZELENA / ORANZOVA / CERVENA
    public string StavPripravy { get; set; } = "PRIPRAVENA";
    public string Zprava { get; set; } = string.Empty;
}
