using System;
using Microsoft.Data.Sqlite;

namespace RezervaceMistnosti
{
    public class UzivatelGateway
    {
        private readonly SqliteConnection _conn;
        private readonly IdentityMap _map;

        public UzivatelGateway(SqliteConnection conn, IdentityMap map)
        {
            _conn = conn;
            _map = map;
        }

        public void Insert(Uzivatel u, SqliteTransaction tx)
        {
            using var cmd = _conn.CreateCommand();
            cmd.Transaction = tx;

            cmd.CommandText = @"INSERT INTO Uzivatel 
                (Typ, Jmeno, Email, Username, PasswordHash, PasswordSalt, Role, Oddeleni, PridelenaBudova, UrovenPristupu) 
                VALUES 
                (@typ, @jmeno, @email, @username, @passwordHash, @passwordSalt, @role, @oddeleni, @pridelenaBudova, @urovenPristupu); 
                SELECT last_insert_rowid();";

            cmd.Parameters.AddWithValue("@jmeno", u.Jmeno ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@email", u.Email ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@username", u.Username ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@passwordHash", u.PasswordHash ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@passwordSalt", u.PasswordSalt ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@role", u.Role.ToString());

            cmd.Parameters.AddWithValue("@oddeleni", DBNull.Value);
            cmd.Parameters.AddWithValue("@pridelenaBudova", DBNull.Value);
            cmd.Parameters.AddWithValue("@urovenPristupu", DBNull.Value);

            switch (u)
            {
                case PracovnikRecepce r:
                    cmd.Parameters.AddWithValue("@typ", "R");
                    cmd.Parameters["@oddeleni"].Value = r.Oddeleni ?? (object)DBNull.Value;
                    cmd.Parameters["@pridelenaBudova"].Value = r.PridelenaBudova ?? (object)DBNull.Value;
                    cmd.Parameters["@urovenPristupu"].Value = r.UrovenPristupu;
                    break;

                case BeznyUzivatel b:
                    cmd.Parameters.AddWithValue("@typ", "B");
                    cmd.Parameters["@oddeleni"].Value = b.Oddeleni ?? (object)DBNull.Value;
                    break;

                default:
                    throw new ArgumentException("Neznámý typ uživatele při mapování STI.");
            }

            u.Id = Convert.ToInt32(cmd.ExecuteScalar());
            _map.Add(u.Id, u);
        }

        private const string SelectColumns =
            "SELECT Id, Typ, Jmeno, Email, Username, PasswordHash, PasswordSalt, Role, Oddeleni, PridelenaBudova, UrovenPristupu FROM Uzivatel";

        public Uzivatel FindById(int id)
        {
            var cached = _map.Get<Uzivatel>(id);
            if (cached != null) return cached;

            using var cmd = _conn.CreateCommand();
            cmd.CommandText = $"{SelectColumns} WHERE Id = @id";
            cmd.Parameters.AddWithValue("@id", id);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return MapFromReader(reader);
            }
            return null;
        }

        public Uzivatel? FindByUsername(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return null;

            using var cmd = _conn.CreateCommand();
            cmd.CommandText = $"{SelectColumns} WHERE Username = @username";
            cmd.Parameters.AddWithValue("@username", username);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                int id = reader.GetInt32(0);
                var cached = _map.Get<Uzivatel>(id);
                if (cached != null) return cached;

                return MapFromReader(reader);
            }
            return null;
        }

        private Uzivatel? MapFromReader(SqliteDataReader reader)
        {
            int uId = reader.GetInt32(0);
            string typ = reader.GetString(1);
            string jmeno = reader.IsDBNull(2) ? null : reader.GetString(2);
            string email = reader.IsDBNull(3) ? null : reader.GetString(3);
            string username = reader.IsDBNull(4) ? null : reader.GetString(4);
            string passwordHash = reader.IsDBNull(5) ? null : reader.GetString(5);
            string passwordSalt = reader.IsDBNull(6) ? null : reader.GetString(6);
            string roleText = reader.IsDBNull(7) ? null : reader.GetString(7);
            string oddeleni = reader.IsDBNull(8) ? null : reader.GetString(8);

            RoleUzivatele parsedRole = Enum.TryParse<RoleUzivatele>(roleText, out var rVal)
                ? rVal
                : (typ == "R" ? RoleUzivatele.PracovnikRecepce : RoleUzivatele.BeznyUzivatel);

            Uzivatel? u = typ switch
            {
                "R" => new PracovnikRecepce
                {
                    Id = uId,
                    Jmeno = jmeno,
                    Email = email,
                    Username = username,
                    PasswordHash = passwordHash,
                    PasswordSalt = passwordSalt,
                    Role = parsedRole,
                    Oddeleni = oddeleni,
                    PridelenaBudova = reader.IsDBNull(9) ? null : reader.GetString(9),
                    UrovenPristupu = reader.IsDBNull(10) ? 0 : reader.GetInt32(10)
                },
                "B" => new BeznyUzivatel
                {
                    Id = uId,
                    Jmeno = jmeno,
                    Email = email,
                    Username = username,
                    PasswordHash = passwordHash,
                    PasswordSalt = passwordSalt,
                    Role = parsedRole,
                    Oddeleni = oddeleni
                },
                _ => null
            };

            if (u != null)
            {
                _map.Add(u.Id, u);
            }
            return u;
        }
    }
}