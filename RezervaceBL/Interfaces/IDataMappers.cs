using RezervaceBL.DTO;
using RezervaceBL.Entities;

namespace RezervaceBL.Interfaces;

public interface IBudovaMapper
{
    List<Budova> NacistVse();
    Budova? NajitDleId(int id);
}

public interface IMistnostMapper
{
    List<Mistnost> NajitVolne(int budovaId, int minimalniKapacita, DateTime casOd, DateTime casDo);
    List<Mistnost> NacistVse();
    Mistnost? NajitDleId(int id);
    void Aktualizovat(Mistnost mistnost);
}

public interface IUzivatelMapper
{
    Uzivatel? NajitDleId(int id);
    Uzivatel? NajitDleUsername(string username);
    List<Uzivatel> NacistVse();
}

public interface IRezervaceMapper
{
    void Ulozit(Rezervace rezervace);
    void AktualizovatRezervaci(Rezervace rezervace);
    void AktualizovatStavSluzeb(Rezervace rezervace);
    Rezervace? NajitDleId(int id);
    List<Rezervace> NajitDleUzivatele(int uzivatelId);
    List<Rezervace> NajitKolidujici(int mistnostId, DateTime casOd, DateTime casDo);
    List<RezervaceDetailDto> NacistCekajiciSluzbyDto();
    List<RezervaceDetailDto> NacistRezervaceUzivateleDto(int uzivatelId);
    void ZapsatAudit(int? rezervaceId, int? uzivatelId, string akce, string popis);
}

public interface IUdrzbaMapper
{
    void UlozitDenik(DenikUdrzby zaznam);
    void UlozitZavadu(TechnickaZavada zavada);
    List<TechnickaZavada> NacistOtevreneZavady(int? mistnostId = null);
    List<DenikUdrzby> NacistPosledniDenik(int? mistnostId = null);
    void VyresitZavadu(int zavadaId);
}

public interface IKatalogSluzebMapper
{
    List<KatalogSluzeb> NacistKatalog(int? budovaId = null);
    KatalogSluzeb? NajitDleId(int id);
    void AktualizovatSklad(KatalogSluzeb sluzba);
}

public interface IUnitOfWork : IDisposable
{
    IBudovaMapper Budovy { get; }
    IMistnostMapper Mistnosti { get; }
    IUzivatelMapper Uzivatele { get; }
    IRezervaceMapper Rezervace { get; }
    IUdrzbaMapper Udrzba { get; }
    void BeginTransaction();
    void Commit();
    void Rollback();
}

/// <summary>
/// GoF Abstract Factory: odděluje vytváření SQL a XML mapperů od obchodní logiky (BL).
/// </summary>
public interface IDataStorageFactory
{
    IUnitOfWork CreateUnitOfWork();
    IKatalogSluzebMapper CreateKatalogSluzebMapper();
}
