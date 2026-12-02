using Microsoft.Data.SqlClient;
using RezervaceBL.DTO;
using RezervaceBL.Entities;
using RezervaceBL.Interfaces;

namespace RezervaceDAL.Sql;

/// <summary>
/// Data Mapper pro Rezervace včetně kolekce PolozkaSluzby (ukládání do 2 tabulek v jedné transakci)
/// a skládání RezervaceDetailDto pro UI.
/// </summary>
public class SqlRezervaceMapper : IRezervaceMapper
{
    private readonly DatabaseConnection _db;
    private readonly IdentityMap _map;

    public SqlRezervaceMapper(DatabaseConnection db, IdentityMap map)
    {
        _db = db;
        _map = map;
    }

    public void Ulozit(Rezervace r)
    {
        const string insertRez = @"
            INSERT INTO Rezervace (CisloRezervace, UzivatelId, MistnostId, CasOd, CasDo, PocetOsob, UcelSchuzky, Stav, JeVip, PrioritniToken)
            VALUES (@cislo, @uzivId, @mistId, @casOd, @casDo, @pocet, @ucel, @stav, @vip, @token);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        using (var cmd = _db.CreateCommand(insertRez))
        {
            cmd.Parameters.AddWithValue("@cislo", r.CisloRezervace);
            cmd.Parameters.AddWithValue("@uzivId", r.UzivatelId);
            cmd.Parameters.AddWithValue("@mistId", r.MistnostId);
            cmd.Parameters.AddWithValue("@casOd", r.CasOd);
            cmd.Parameters.AddWithValue("@casDo", r.CasDo);
            cmd.Parameters.AddWithValue("@pocet", r.PocetOsob);
            cmd.Parameters.AddWithValue("@ucel", r.UcelSchuzky);
            cmd.Parameters.AddWithValue("@stav", r.Stav);
            cmd.Parameters.AddWithValue("@vip", r.JeVip);
            cmd.Parameters.AddWithValue("@token", (object?)r.PrioritniToken ?? DBNull.Value);

            r.Id = Convert.ToInt32(cmd.ExecuteScalar());
        }

        const string insertPol = @"
            INSERT INTO PolozkaSluzby (RezervaceId, KatalogSluzebId, NazevSluzby, PocetKusu, JednotkovaCena, CelkovaCena, StavSchvaleni, PoznamkaOrganizatora, KomentarRecepce)
            VALUES (@rezId, @katId, @nazev, @pocet, @jcena, @ccena, @stav, @poznamka, @komentar);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        foreach (var pol in r.Polozky)
        {
            pol.RezervaceId = r.Id;
            using var cmdPol = _db.CreateCommand(insertPol);
            cmdPol.Parameters.AddWithValue("@rezId", pol.RezervaceId);
            cmdPol.Parameters.AddWithValue("@katId", pol.KatalogSluzebId);
            cmdPol.Parameters.AddWithValue("@nazev", pol.NazevSluzby);
            cmdPol.Parameters.AddWithValue("@pocet", pol.PocetKusu);
            cmdPol.Parameters.AddWithValue("@jcena", pol.JednotkovaCena);
            cmdPol.Parameters.AddWithValue("@ccena", pol.CelkovaCena);
            cmdPol.Parameters.AddWithValue("@stav", pol.StavSchvaleni);
            cmdPol.Parameters.AddWithValue("@poznamka", (object?)pol.PoznamkaOrganizatora ?? DBNull.Value);
            cmdPol.Parameters.AddWithValue("@komentar", (object?)pol.KomentarRecepce ?? DBNull.Value);

            pol.Id = Convert.ToInt32(cmdPol.ExecuteScalar());
        }

        _map.Add(r.Id, r);
    }

    public void AktualizovatRezervaci(Rezervace r)
    {
        const string sql = @"
            UPDATE Rezervace
            SET MistnostId = @mid, Stav = @stav, PrioritniToken = @token
            WHERE Id = @id";

        using var cmd = _db.CreateCommand(sql);
        cmd.Parameters.AddWithValue("@mid", r.MistnostId);
        cmd.Parameters.AddWithValue("@stav", r.Stav);
        cmd.Parameters.AddWithValue("@token", (object?)r.PrioritniToken ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@id", r.Id);
        cmd.ExecuteNonQuery();
    }

    public void AktualizovatStavSluzeb(Rezervace r)
    {
        const string sql = @"
            UPDATE PolozkaSluzby
            SET StavSchvaleni = @stav, KomentarRecepce = @komentar
            WHERE Id = @id";

        foreach (var pol in r.Polozky)
        {
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@stav", pol.StavSchvaleni);
            cmd.Parameters.AddWithValue("@komentar", (object?)pol.KomentarRecepce ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@id", pol.Id);
            cmd.ExecuteNonQuery();
        }
    }

    public Rezervace? NajitDleId(int id)
    {
        var cached = _map.Get<Rezervace>(id);
        if (cached != null) return cached;

        const string sql = @"
            SELECT Id, CisloRezervace, UzivatelId, MistnostId, CasOd, CasDo, PocetOsob, UcelSchuzky, Stav, JeVip, PrioritniToken
            FROM Rezervace WHERE Id = @id";

        Rezervace? rez = null;
        using (var cmd = _db.CreateCommand(sql))
        {
            cmd.Parameters.AddWithValue("@id", id);
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
                rez = MapRezervace(reader);
        }

        if (rez != null)
        {
            rez.Polozky = NacistPolozky(rez.Id);
            _map.Add(rez.Id, rez);
        }
        return rez;
    }

    public List<Rezervace> NajitDleUzivatele(int uzivatelId)
    {
        const string sql = @"
            SELECT Id, CisloRezervace, UzivatelId, MistnostId, CasOd, CasDo, PocetOsob, UcelSchuzky, Stav, JeVip, PrioritniToken
            FROM Rezervace WHERE UzivatelId = @uid ORDER BY CasOd DESC";

        var list = new List<Rezervace>();
        using (var cmd = _db.CreateCommand(sql))
        {
            cmd.Parameters.AddWithValue("@uid", uzivatelId);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                list.Add(MapRezervace(reader));
        }

        foreach (var r in list)
        {
            r.Polozky = NacistPolozky(r.Id);
            _map.Add(r.Id, r);
        }
        return list;
    }

    public List<Rezervace> NajitKolidujici(int mistnostId, DateTime casOd, DateTime casDo)
    {
        const string sql = @"
            SELECT Id, CisloRezervace, UzivatelId, MistnostId, CasOd, CasDo, PocetOsob, UcelSchuzky, Stav, JeVip, PrioritniToken
            FROM Rezervace WITH (UPDLOCK, HOLDLOCK)
            WHERE MistnostId = @mistId
              AND Stav NOT IN ('ZRUSENA', 'ZRUSENO_SERVISEM')
              AND CasOd < @casDo
              AND @casOd < CasDo";

        var list = new List<Rezervace>();
        using var cmd = _db.CreateCommand(sql);
        cmd.Parameters.AddWithValue("@mistId", mistnostId);
        cmd.Parameters.AddWithValue("@casOd", casOd);
        cmd.Parameters.AddWithValue("@casDo", casDo);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            list.Add(MapRezervace(reader));

        return list;
    }

    public List<RezervaceDetailDto> NacistCekajiciSluzbyDto()
    {
        const string sql = @"
            SELECT r.Id, r.CisloRezervace, m.BudovaId, b.Nazev, m.KodMistnosti, m.Nazev,
                   u.Jmeno, u.Email, r.CasOd, r.CasDo, r.PocetOsob, r.UcelSchuzky, r.Stav, r.JeVip, r.PrioritniToken
            FROM Rezervace r
            INNER JOIN Mistnost m ON m.Id = r.MistnostId
            INNER JOIN Budova b ON b.Id = m.BudovaId
            INNER JOIN Uzivatel u ON u.Id = r.UzivatelId
            WHERE EXISTS (
                SELECT 1 FROM PolozkaSluzby p
                WHERE p.RezervaceId = r.Id AND p.StavSchvaleni = 'CEKA_NA_SCHVALENI'
            )
            ORDER BY r.CasOd ASC";

        return NacistDetailDtos(sql, null);
    }

    public List<RezervaceDetailDto> NacistRezervaceUzivateleDto(int uzivatelId)
    {
        const string sql = @"
            SELECT r.Id, r.CisloRezervace, m.BudovaId, b.Nazev, m.KodMistnosti, m.Nazev,
                   u.Jmeno, u.Email, r.CasOd, r.CasDo, r.PocetOsob, r.UcelSchuzky, r.Stav, r.JeVip, r.PrioritniToken
            FROM Rezervace r
            INNER JOIN Mistnost m ON m.Id = r.MistnostId
            INNER JOIN Budova b ON b.Id = m.BudovaId
            INNER JOIN Uzivatel u ON u.Id = r.UzivatelId
            WHERE r.UzivatelId = @uid
            ORDER BY r.Id DESC";

        return NacistDetailDtos(sql, uzivatelId);
    }

    public void ZapsatAudit(int? rezervaceId, int? uzivatelId, string akce, string popis)
    {
        const string sql = @"
            INSERT INTO AuditLog (RezervaceId, UzivatelId, CasZaznamu, Akce, Popis)
            VALUES (@rezId, @uzivId, @cas, @akce, @popis)";

        using var cmd = _db.CreateCommand(sql);
        cmd.Parameters.AddWithValue("@rezId", (object?)rezervaceId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@uzivId", (object?)uzivatelId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@cas", DateTime.Now);
        cmd.Parameters.AddWithValue("@akce", akce);
        cmd.Parameters.AddWithValue("@popis", popis);
        cmd.ExecuteNonQuery();
    }

    private List<RezervaceDetailDto> NacistDetailDtos(string sql, int? uzivatelId)
    {
        var result = new List<RezervaceDetailDto>();
        using (var cmd = _db.CreateCommand(sql))
        {
            if (uzivatelId.HasValue)
                cmd.Parameters.AddWithValue("@uid", uzivatelId.Value);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new RezervaceDetailDto
                {
                    RezervaceId = reader.GetInt32(0),
                    CisloRezervace = reader.GetString(1),
                    BudovaId = reader.GetInt32(2),
                    NazevBudovy = reader.GetString(3),
                    KodMistnosti = reader.GetString(4),
                    NazevMistnosti = reader.GetString(5),
                    JmenoOrganizatora = reader.GetString(6),
                    EmailOrganizatora = reader.GetString(7),
                    CasOd = reader.GetDateTime(8),
                    CasDo = reader.GetDateTime(9),
                    PocetOsob = reader.GetInt32(10),
                    UcelSchuzky = reader.GetString(11),
                    StavRezervace = reader.GetString(12),
                    JeVip = !reader.IsDBNull(13) && reader.GetBoolean(13),
                    PrioritniToken = reader.IsDBNull(14) ? null : reader.GetString(14)
                });
            }
        }

        foreach (var dto in result)
        {
            var polozky = NacistPolozky(dto.RezervaceId);
            dto.PocetPolozek = polozky.Count;
            dto.CelkovaCenaSluzeb = polozky.Sum(p => p.CelkovaCena);
            dto.PoznamkaOrganizatora = polozky.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p.PoznamkaOrganizatora))?.PoznamkaOrganizatora;
            dto.KomentarRecepce = polozky.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p.KomentarRecepce))?.KomentarRecepce;
            dto.StavSluzeb = polozky.Count == 0
                ? "BEZ_SLUZEB"
                : polozky.Any(p => p.StavSchvaleni == "CEKA_NA_SCHVALENI")
                    ? "CEKA_NA_SCHVALENI"
                    : polozky.First().StavSchvaleni;

            dto.Polozky = polozky.Select(p => new PolozkaSluzbyDetailDto
            {
                PolozkaId = p.Id,
                KatalogSluzebId = p.KatalogSluzebId,
                NazevSluzby = p.NazevSluzby,
                PocetKusu = p.PocetKusu,
                JednotkovaCena = p.JednotkovaCena,
                CelkovaCena = p.CelkovaCena,
                StavSchvaleni = p.StavSchvaleni
            }).ToList();
        }

        return result;
    }

    private List<PolozkaSluzby> NacistPolozky(int rezervaceId)
    {
        const string sql = @"
            SELECT Id, RezervaceId, KatalogSluzebId, NazevSluzby, PocetKusu, JednotkovaCena, CelkovaCena,
                   StavSchvaleni, PoznamkaOrganizatora, KomentarRecepce
            FROM PolozkaSluzby WHERE RezervaceId = @rezId ORDER BY Id";

        var list = new List<PolozkaSluzby>();
        using var cmd = _db.CreateCommand(sql);
        cmd.Parameters.AddWithValue("@rezId", rezervaceId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new PolozkaSluzby
            {
                Id = reader.GetInt32(0),
                RezervaceId = reader.GetInt32(1),
                KatalogSluzebId = reader.GetInt32(2),
                NazevSluzby = reader.GetString(3),
                PocetKusu = reader.GetInt32(4),
                JednotkovaCena = reader.GetDecimal(5),
                CelkovaCena = reader.GetDecimal(6),
                StavSchvaleni = reader.GetString(7),
                PoznamkaOrganizatora = reader.IsDBNull(8) ? null : reader.GetString(8),
                KomentarRecepce = reader.IsDBNull(9) ? null : reader.GetString(9)
            });
        }
        return list;
    }

    private static Rezervace MapRezervace(SqlDataReader reader)
    {
        return new Rezervace
        {
            Id = reader.GetInt32(0),
            CisloRezervace = reader.GetString(1),
            UzivatelId = reader.GetInt32(2),
            MistnostId = reader.GetInt32(3),
            CasOd = reader.GetDateTime(4),
            CasDo = reader.GetDateTime(5),
            PocetOsob = reader.GetInt32(6),
            UcelSchuzky = reader.GetString(7),
            Stav = reader.GetString(8),
            JeVip = !reader.IsDBNull(9) && reader.GetBoolean(9),
            PrioritniToken = reader.IsDBNull(10) ? null : reader.GetString(10)
        };
    }
}
