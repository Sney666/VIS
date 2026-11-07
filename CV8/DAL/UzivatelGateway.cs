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
                (Typ, Jmeno, Email, Oddeleni, PridelenaBudova, UrovenPristupu) 
                VALUES 
                (@typ, @jmeno, @email, @oddeleni, @pridelenaBudova, @urovenPristupu); 
                SELECT last_insert_rowid();";

            cmd.Parameters.AddWithValue("@jmeno", u.Jmeno ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@email", u.Email ?? (object)DBNull.Value);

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

        public Uzivatel FindById(int id)
        {
            var cached = _map.Get<Uzivatel>(id);
            if (cached != null) return cached;

            using var cmd = _conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Typ, Jmeno, Email, Oddeleni, PridelenaBudova, UrovenPristupu FROM Uzivatel WHERE Id = @id";
            cmd.Parameters.AddWithValue("@id", id);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                string typ = reader.GetString(1);
                Uzivatel u = null;

                int uId = reader.GetInt32(0);
                string jmeno = reader.IsDBNull(2) ? null : reader.GetString(2);
                string email = reader.IsDBNull(3) ? null : reader.GetString(3);
                string oddeleni = reader.IsDBNull(4) ? null : reader.GetString(4);

                switch (typ)
                {
                    case "R":
                        u = new PracovnikRecepce
                        {
                            Id = uId,
                            Jmeno = jmeno,
                            Email = email,
                            Oddeleni = oddeleni,
                            PridelenaBudova = reader.IsDBNull(5) ? null : reader.GetString(5),
                            UrovenPristupu = reader.IsDBNull(6) ? 0 : reader.GetInt32(6)
                        };
                        break;

                    case "B":
                        u = new BeznyUzivatel
                        {
                            Id = uId,
                            Jmeno = jmeno,
                            Email = email,
                            Oddeleni = oddeleni
                        };
                        break;
                }

                if (u != null)
                {
                    _map.Add(u.Id, u);
                }
                return u;
            }
            return null;
        }
    }
}