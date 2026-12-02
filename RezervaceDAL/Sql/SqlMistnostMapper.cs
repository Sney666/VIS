using Microsoft.Data.SqlClient;
using RezervaceBL.Entities;
using RezervaceBL.Interfaces;

namespace RezervaceDAL.Sql;

public class SqlMistnostMapper : IMistnostMapper
{
    private const string SelectColumns = @"
        SELECT m.Id, m.BudovaId, m.KodMistnosti, m.Nazev, b.Nazev AS BudovaNazev,
               m.Patro, m.Kapacita, m.StavMistnosti, m.StavPripravy, m.PosledniUklidCas,
               m.OdstavkaOd, m.OdstavkaDo, m.DuvodOdstavky, m.Vybaveni, m.Delka, m.Sirka
        FROM Mistnost m
        INNER JOIN Budova b ON b.Id = m.BudovaId";

    private readonly DatabaseConnection _db;
    private readonly IdentityMap _map;

    public SqlMistnostMapper(DatabaseConnection db, IdentityMap map)
    {
        _db = db;
        _map = map;
    }

    public List<Mistnost> NajitVolne(int budovaId, int minimalniKapacita, DateTime casOd, DateTime casDo)
    {
        string sql = $@"
            {SelectColumns}
            WHERE m.BudovaId = @budovaId
              AND m.StavMistnosti = 'VOLNA'
              AND m.Kapacita >= @kapacita
              AND NOT EXISTS (
                  SELECT 1 FROM Rezervace r
                  WHERE r.MistnostId = m.Id
                    AND r.Stav NOT IN ('ZRUSENA', 'ZRUSENO_SERVISEM')
                    AND r.CasOd < @casDo
                    AND @casOd < r.CasDo
              )
            ORDER BY m.Kapacita, m.KodMistnosti";

        using var cmd = _db.CreateCommand(sql);
        cmd.Parameters.AddWithValue("@budovaId", budovaId);
        cmd.Parameters.AddWithValue("@kapacita", minimalniKapacita);
        cmd.Parameters.AddWithValue("@casOd", casOd);
        cmd.Parameters.AddWithValue("@casDo", casDo);

        var result = new List<Mistnost>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            result.Add(MapRow(reader));
        }
        return result;
    }

    public List<Mistnost> NacistVse()
    {
        string sql = $"{SelectColumns} ORDER BY m.BudovaId, m.KodMistnosti";
        using var cmd = _db.CreateCommand(sql);
        var result = new List<Mistnost>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            result.Add(MapRow(reader));
        }
        return result;
    }

    public Mistnost? NajitDleId(int id)
    {
        var cached = _map.Get<Mistnost>(id);
        if (cached != null) return cached;

        using var cmd = _db.CreateCommand($"{SelectColumns} WHERE m.Id = @id");
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? MapRow(reader) : null;
    }

    public void Aktualizovat(Mistnost m)
    {
        const string sql = @"
            UPDATE Mistnost
            SET StavMistnosti = @stavM,
                StavPripravy = @stavP,
                PosledniUklidCas = @uklidCas,
                OdstavkaOd = @odOd,
                OdstavkaDo = @odDo,
                DuvodOdstavky = @duvod
            WHERE Id = @id";

        using var cmd = _db.CreateCommand(sql);
        cmd.Parameters.AddWithValue("@stavM", m.StavMistnosti);
        cmd.Parameters.AddWithValue("@stavP", m.StavPripravy);
        cmd.Parameters.AddWithValue("@uklidCas", (object?)m.PosledniUklidCas ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@odOd", (object?)m.OdstavkaOd ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@odDo", (object?)m.OdstavkaDo ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@duvod", (object?)m.DuvodOdstavky ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@id", m.Id);
        cmd.ExecuteNonQuery();
    }

    private Mistnost MapRow(SqlDataReader reader)
    {
        int id = reader.GetInt32(0);
        var cached = _map.Get<Mistnost>(id);
        if (cached != null) return cached;

        var m = new Mistnost
        {
            Id = id,
            BudovaId = reader.GetInt32(1),
            KodMistnosti = reader.GetString(2),
            Nazev = reader.GetString(3),
            Budova = reader.GetString(4),
            Patro = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
            Kapacita = reader.GetInt32(6),
            StavMistnosti = reader.GetString(7),
            StavPripravy = reader.IsDBNull(8) ? "PRIPRAVENA" : reader.GetString(8),
            PosledniUklidCas = reader.IsDBNull(9) ? null : reader.GetDateTime(9),
            OdstavkaOd = reader.IsDBNull(10) ? null : reader.GetDateTime(10),
            OdstavkaDo = reader.IsDBNull(11) ? null : reader.GetDateTime(11),
            DuvodOdstavky = reader.IsDBNull(12) ? null : reader.GetString(12),
            Vybaveni = reader.IsDBNull(13) ? string.Empty : reader.GetString(13),
            Rozmery = new Rozmery
            {
                Delka = reader.GetInt32(14),
                Sirka = reader.GetInt32(15)
            }
        };
        _map.Add(m.Id, m);
        return m;
    }
}
