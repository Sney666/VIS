using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace RezervaceMistnosti
{
    public class RezervaceGateway
    {
        private readonly SqliteConnection _conn;
        private readonly IdentityMap _map;

        public RezervaceGateway(SqliteConnection conn, IdentityMap map)
        {
            _conn = conn;
            _map = map;
        }

        public void Insert(Rezervace r, SqliteTransaction tx)
        {
            using var cmd = _conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"INSERT INTO Rezervace (UzivatelId, MistnostId, PocetOsob, Stav) 
                                VALUES (@uid, @mid, @pocet, @stav); 
                                SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@uid", r.UzivatelId);
            cmd.Parameters.AddWithValue("@mid", r.MistnostId);
            cmd.Parameters.AddWithValue("@pocet", r.PocetOsob);
            cmd.Parameters.AddWithValue("@stav", r.Stav);

            r.Id = Convert.ToInt32(cmd.ExecuteScalar());
            _map.Add(r.Id, r);
        }

        public void Update(Rezervace r, SqliteTransaction tx)
        {
            using var cmd = _conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "UPDATE Rezervace SET Stav = @stav, PocetOsob = @pocet WHERE Id = @id";
            cmd.Parameters.AddWithValue("@stav", r.Stav);
            cmd.Parameters.AddWithValue("@pocet", r.PocetOsob);
            cmd.Parameters.AddWithValue("@id", r.Id);
            cmd.ExecuteNonQuery();
        }

        public void Delete(int id, SqliteTransaction tx)
        {
            using var cmd = _conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM Rezervace WHERE Id = @id";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }

        public Rezervace FindById(int id)
        {
            var cached = _map.Get<Rezervace>(id);
            if (cached != null)
            {
                Console.WriteLine($"[Identity Map] Rezervace ID {id} vrácena přímo z paměti.");
                return cached;
            }

            Console.WriteLine($"[SQL] Čtu rezervaci ID {id} z databáze.");
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = "SELECT Id, UzivatelId, MistnostId, PocetOsob, Stav FROM Rezervace WHERE Id = @id";
            cmd.Parameters.AddWithValue("@id", id);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                var r = new Rezervace
                {
                    Id = reader.GetInt32(0),
                    UzivatelId = reader.GetInt32(1),
                    MistnostId = reader.GetInt32(2),
                    PocetOsob = reader.GetInt32(3),
                    Stav = reader.GetString(4)
                };
                _map.Add(r.Id, r);
                return r;
            }
            return null;
        }

        public List<Rezervace> FindByUzivatelId(int uzivatelId)
        {
            var list = new List<Rezervace>();
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = "SELECT Id, UzivatelId, MistnostId, PocetOsob, Stav FROM Rezervace WHERE UzivatelId = @uid";
            cmd.Parameters.AddWithValue("@uid", uzivatelId);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                int id = reader.GetInt32(0);
                var cached = _map.Get<Rezervace>(id);
                if (cached != null)
                {
                    list.Add(cached);
                }
                else
                {
                    var r = new Rezervace
                    {
                        Id = id,
                        UzivatelId = reader.GetInt32(1),
                        MistnostId = reader.GetInt32(2),
                        PocetOsob = reader.GetInt32(3),
                        Stav = reader.GetString(4)
                    };
                    _map.Add(r.Id, r);
                    list.Add(r);
                }
            }
            return list;
        }
    }
}