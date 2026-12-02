using RezervaceBL.Entities;
using RezervaceBL.Interfaces;

namespace RezervaceDAL.Sql;

public class SqlBudovaMapper : IBudovaMapper
{
    private readonly DatabaseConnection _db;
    private readonly IdentityMap _map;

    public SqlBudovaMapper(DatabaseConnection db, IdentityMap map)
    {
        _db = db;
        _map = map;
    }

    public List<Budova> NacistVse()
    {
        var result = new List<Budova>();
        using var cmd = _db.CreateCommand("SELECT Id, Nazev, Adresa, Mesto FROM Budova ORDER BY Id");
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            int id = reader.GetInt32(0);
            var cached = _map.Get<Budova>(id);
            if (cached != null)
            {
                result.Add(cached);
                continue;
            }

            var b = new Budova
            {
                Id = id,
                Nazev = reader.GetString(1),
                Adresa = reader.GetString(2),
                Mesto = reader.GetString(3)
            };
            _map.Add(b.Id, b);
            result.Add(b);
        }
        return result;
    }

    public Budova? NajitDleId(int id)
    {
        var cached = _map.Get<Budova>(id);
        if (cached != null) return cached;

        using var cmd = _db.CreateCommand("SELECT Id, Nazev, Adresa, Mesto FROM Budova WHERE Id = @id");
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;

        var b = new Budova
        {
            Id = reader.GetInt32(0),
            Nazev = reader.GetString(1),
            Adresa = reader.GetString(2),
            Mesto = reader.GetString(3)
        };
        _map.Add(b.Id, b);
        return b;
    }
}
