using RezervaceBL.Entities;
using RezervaceBL.Interfaces;

namespace RezervaceDAL.Sql;

public class SqlUdrzbaMapper : IUdrzbaMapper
{
    private readonly DatabaseConnection _db;

    public SqlUdrzbaMapper(DatabaseConnection db)
    {
        _db = db;
    }

    public void UlozitDenik(DenikUdrzby d)
    {
        const string sql = @"
            INSERT INTO DenikUdrzby (MistnostId, PracovnikId, TypUkonu, CasDokonceni, StavUkonu, Poznamka)
            VALUES (@mid, @pid, @typ, @cas, @stav, @pozn);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        using var cmd = _db.CreateCommand(sql);
        cmd.Parameters.AddWithValue("@mid", d.MistnostId);
        cmd.Parameters.AddWithValue("@pid", d.PracovnikId);
        cmd.Parameters.AddWithValue("@typ", d.TypUkonu);
        cmd.Parameters.AddWithValue("@cas", d.CasDokonceni);
        cmd.Parameters.AddWithValue("@stav", d.StavUkonu);
        cmd.Parameters.AddWithValue("@pozn", (object?)d.Poznamka ?? DBNull.Value);
        d.Id = Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void UlozitZavadu(TechnickaZavada z)
    {
        const string sql = @"
            INSERT INTO TechnickaZavada (MistnostId, Kategorie, Popis, OmezujeProvoz, StavZavady, CasNahlaseni)
            VALUES (@mid, @kat, @popis, @omez, @stav, @cas);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        using var cmd = _db.CreateCommand(sql);
        cmd.Parameters.AddWithValue("@mid", z.MistnostId);
        cmd.Parameters.AddWithValue("@kat", z.Kategorie);
        cmd.Parameters.AddWithValue("@popis", z.Popis);
        cmd.Parameters.AddWithValue("@omez", z.OmezujeProvoz);
        cmd.Parameters.AddWithValue("@stav", z.StavZavady);
        cmd.Parameters.AddWithValue("@cas", z.CasNahlaseni);
        z.Id = Convert.ToInt32(cmd.ExecuteScalar());
    }

    public List<TechnickaZavada> NacistOtevreneZavady(int? mistnostId = null)
    {
        string sql = @"
            SELECT z.Id, z.MistnostId, m.KodMistnosti, z.Kategorie, z.Popis, z.OmezujeProvoz, z.StavZavady, z.CasNahlaseni
            FROM TechnickaZavada z
            INNER JOIN Mistnost m ON m.Id = z.MistnostId
            WHERE z.StavZavady = 'NAHLASENA'";

        if (mistnostId.HasValue)
            sql += " AND z.MistnostId = @mid";
        sql += " ORDER BY z.OmezujeProvoz DESC, z.CasNahlaseni DESC";

        using var cmd = _db.CreateCommand(sql);
        if (mistnostId.HasValue)
            cmd.Parameters.AddWithValue("@mid", mistnostId.Value);

        var list = new List<TechnickaZavada>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new TechnickaZavada
            {
                Id = reader.GetInt32(0),
                MistnostId = reader.GetInt32(1),
                KodMistnosti = reader.GetString(2),
                Kategorie = reader.GetString(3),
                Popis = reader.GetString(4),
                OmezujeProvoz = reader.GetBoolean(5),
                StavZavady = reader.GetString(6),
                CasNahlaseni = reader.GetDateTime(7)
            });
        }
        return list;
    }

    public List<DenikUdrzby> NacistPosledniDenik(int? mistnostId = null)
    {
        string sql = @"
            SELECT TOP 30 d.Id, d.MistnostId, d.PracovnikId, u.Jmeno, d.TypUkonu, d.CasDokonceni, d.StavUkonu, d.Poznamka
            FROM DenikUdrzby d
            INNER JOIN Uzivatel u ON u.Id = d.PracovnikId";

        if (mistnostId.HasValue)
            sql += " WHERE d.MistnostId = @mid";
        sql += " ORDER BY d.CasDokonceni DESC";

        using var cmd = _db.CreateCommand(sql);
        if (mistnostId.HasValue)
            cmd.Parameters.AddWithValue("@mid", mistnostId.Value);

        var list = new List<DenikUdrzby>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new DenikUdrzby
            {
                Id = reader.GetInt32(0),
                MistnostId = reader.GetInt32(1),
                PracovnikId = reader.GetInt32(2),
                JmenoPracovnika = reader.GetString(3),
                TypUkonu = reader.GetString(4),
                CasDokonceni = reader.GetDateTime(5),
                StavUkonu = reader.GetString(6),
                Poznamka = reader.IsDBNull(7) ? null : reader.GetString(7)
            });
        }
        return list;
    }

    public void VyresitZavadu(int zavadaId)
    {
        using var cmd = _db.CreateCommand("UPDATE TechnickaZavada SET StavZavady = 'VYRESENA' WHERE Id = @id");
        cmd.Parameters.AddWithValue("@id", zavadaId);
        cmd.ExecuteNonQuery();
    }
}
