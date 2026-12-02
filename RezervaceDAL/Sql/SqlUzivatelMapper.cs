using Microsoft.Data.SqlClient;
using RezervaceBL.Entities;
using RezervaceBL.Interfaces;

namespace RezervaceDAL.Sql;

/// <summary>
/// Data Mapper pro hierarchii Uzivatel využívající Single Table Inheritance (STI).
/// </summary>
public class SqlUzivatelMapper : IUzivatelMapper
{
    private const string SelectColumns =
        "SELECT Id, Typ, Jmeno, Email, Username, PasswordHash, PasswordSalt, Role, Oddeleni, PridelenaBudova, UrovenPristupu FROM Uzivatel";

    private readonly DatabaseConnection _db;
    private readonly IdentityMap _map;

    public SqlUzivatelMapper(DatabaseConnection db, IdentityMap map)
    {
        _db = db;
        _map = map;
    }

    public Uzivatel? NajitDleId(int id)
    {
        var cached = _map.Get<Uzivatel>(id);
        if (cached != null) return cached;

        using var cmd = _db.CreateCommand($"{SelectColumns} WHERE Id = @id");
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? MapRow(reader) : null;
    }

    public Uzivatel? NajitDleUsername(string username)
    {
        using var cmd = _db.CreateCommand($"{SelectColumns} WHERE Username = @username");
        cmd.Parameters.AddWithValue("@username", username);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? MapRow(reader) : null;
    }

    public List<Uzivatel> NacistVse()
    {
        var list = new List<Uzivatel>();
        using var cmd = _db.CreateCommand($"{SelectColumns} ORDER BY Id");
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var u = MapRow(reader);
            if (u != null) list.Add(u);
        }
        return list;
    }

    private Uzivatel? MapRow(SqlDataReader reader)
    {
        int id = reader.GetInt32(0);
        var cached = _map.Get<Uzivatel>(id);
        if (cached != null) return cached;

        string typ = reader.GetString(1);
        string jmeno = reader.GetString(2);
        string email = reader.GetString(3);
        string username = reader.GetString(4);
        string passwordHash = reader.GetString(5);
        string passwordSalt = reader.GetString(6);
        string roleText = reader.GetString(7);
        string oddeleni = reader.IsDBNull(8) ? string.Empty : reader.GetString(8);

        RoleUzivatele role = Enum.TryParse<RoleUzivatele>(roleText, out var parsed)
            ? parsed
            : typ switch
            {
                "R" => RoleUzivatele.PracovnikRecepce,
                "U" => RoleUzivatele.PracovnikUdrzby,
                _ => RoleUzivatele.BeznyUzivatel
            };

        Uzivatel u = typ switch
        {
            "R" => new PracovnikRecepce
            {
                Id = id,
                Jmeno = jmeno,
                Email = email,
                Username = username,
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                Role = role,
                Oddeleni = oddeleni,
                PridelenaBudova = reader.IsDBNull(9) ? string.Empty : reader.GetString(9),
                UrovenPristupu = reader.IsDBNull(10) ? 2 : reader.GetInt32(10)
            },
            "U" => new PracovnikUdrzby
            {
                Id = id,
                Jmeno = jmeno,
                Email = email,
                Username = username,
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                Role = role,
                Smena = string.IsNullOrEmpty(oddeleni) ? "Ranní" : oddeleni
            },
            _ => new BeznyUzivatel
            {
                Id = id,
                Jmeno = jmeno,
                Email = email,
                Username = username,
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                Role = role,
                Oddeleni = oddeleni
            }
        };

        _map.Add(u.Id, u);
        return u;
    }
}
