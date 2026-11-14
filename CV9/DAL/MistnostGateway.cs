using System;
using Microsoft.Data.Sqlite;

namespace RezervaceMistnosti
{
    public class MistnostGateway
    {
        private readonly SqliteConnection _conn;
        private readonly IdentityMap _map;

        public MistnostGateway(SqliteConnection conn, IdentityMap map)
        {
            _conn = conn;
            _map = map;
        }

        public void Insert(Mistnost m, SqliteTransaction tx)
        {
            using var cmd = _conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO Mistnost (Nazev, Kapacita, Delka, Sirka) VALUES (@nazev, @kapacita, @delka, @sirka); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@nazev", m.Nazev);
            cmd.Parameters.AddWithValue("@kapacita", m.Kapacita);
            cmd.Parameters.AddWithValue("@delka", m.Rozmery.Delka);
            cmd.Parameters.AddWithValue("@sirka", m.Rozmery.Sirka);

            m.Id = Convert.ToInt32(cmd.ExecuteScalar());
            _map.Add(m.Id, m);
        }

        public Mistnost FindById(int id)
        {
            var cached = _map.Get<Mistnost>(id);
            if (cached != null) return cached;

            using var cmd = _conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Nazev, Kapacita, Delka, Sirka FROM Mistnost WHERE Id = @id";
            cmd.Parameters.AddWithValue("@id", id);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                var m = new Mistnost
                {
                    Id = reader.GetInt32(0),
                    Nazev = reader.GetString(1),
                    Kapacita = reader.GetInt32(2),
                    Rozmery = new Rozmery
                    {
                        Delka = reader.GetInt32(3),
                        Sirka = reader.GetInt32(4)
                    }
                };
                _map.Add(m.Id, m);
                return m;
            }
            return null;
        }
    }
}