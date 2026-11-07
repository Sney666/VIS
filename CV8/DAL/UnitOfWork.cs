using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace RezervaceMistnosti
{
    public class UnitOfWork : IDisposable
    {
        private readonly SqliteConnection _conn;
        public SqliteConnection Connection => _conn;
        public IdentityMap Map { get; }
        public UzivatelGateway UzivatelGateway { get; }
        public MistnostGateway MistnostGateway { get; }
        public RezervaceGateway RezervaceGateway { get; }

        private readonly List<BaseEntity> _newObjects = new List<BaseEntity>();
        private readonly List<BaseEntity> _modifiedObjects = new List<BaseEntity>();
        private readonly List<BaseEntity> _removedObjects = new List<BaseEntity>();

        public UnitOfWork(string connectionString)
        {
            _conn = new SqliteConnection(connectionString);
            _conn.Open();

            Map = new IdentityMap();
            UzivatelGateway = new UzivatelGateway(_conn, Map);
            MistnostGateway = new MistnostGateway(_conn, Map);
            RezervaceGateway = new RezervaceGateway(_conn, Map);
        }

        public void RegisterNew(BaseEntity entity) => _newObjects.Add(entity);
        public void RegisterModified(BaseEntity entity)
        {
            entity.MarkUpdated();
            _modifiedObjects.Add(entity);
        }
        public void RegisterRemoved(BaseEntity entity) => _removedObjects.Add(entity);

        public void Commit()
        {
            using var tx = _conn.BeginTransaction();
            try
            {
                foreach (var obj in _newObjects)
                    if (obj is Uzivatel u) UzivatelGateway.Insert(u, tx);

                foreach (var obj in _newObjects)
                    if (obj is Mistnost m) MistnostGateway.Insert(m, tx);

                foreach (var obj in _newObjects)
                {
                    if (obj is Rezervace r)
                    {
                        var u = r.GetUzivatel(this);
                        if (u != null && r.UzivatelId == 0)
                            r.UzivatelId = u.Id;

                        RezervaceGateway.Insert(r, tx);
                    }
                }

                foreach (var obj in _modifiedObjects)
                    if (obj is Rezervace r) RezervaceGateway.Update(r, tx);

                foreach (var obj in _removedObjects)
                    if (obj is Rezervace r) RezervaceGateway.Delete(r.Id, tx);

                tx.Commit();
                Clear();
            }
            catch (Exception)
            {
                tx.Rollback();
                Clear();
                throw;
            }
        }

        private void Clear()
        {
            _newObjects.Clear();
            _modifiedObjects.Clear();
            _removedObjects.Clear();
        }

        public void Dispose() => _conn.Dispose();
    }
}