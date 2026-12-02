using RezervaceBL.Interfaces;

namespace RezervaceDAL.Sql;

public class UnitOfWork : IUnitOfWork
{
    private readonly DatabaseConnection _db;
    private readonly IdentityMap _map;

    public IBudovaMapper Budovy { get; }
    public IMistnostMapper Mistnosti { get; }
    public IUzivatelMapper Uzivatele { get; }
    public IRezervaceMapper Rezervace { get; }
    public IUdrzbaMapper Udrzba { get; }

    public UnitOfWork(string connectionString)
    {
        _db = new DatabaseConnection(connectionString);
        _map = new IdentityMap();

        Budovy = new SqlBudovaMapper(_db, _map);
        Mistnosti = new SqlMistnostMapper(_db, _map);
        Uzivatele = new SqlUzivatelMapper(_db, _map);
        Rezervace = new SqlRezervaceMapper(_db, _map);
        Udrzba = new SqlUdrzbaMapper(_db);
    }

    public void BeginTransaction() => _db.BeginTransaction();
    public void Commit() => _db.Commit();
    public void Rollback() => _db.Rollback();
    public void Dispose() => _db.Dispose();
}
