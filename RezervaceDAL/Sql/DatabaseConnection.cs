using Microsoft.Data.SqlClient;

namespace RezervaceDAL.Sql;

public class DatabaseConnection : IDisposable
{
    private readonly string _connectionString;
    private SqlConnection? _connection;
    public SqlTransaction? CurrentTransaction { get; private set; }

    public DatabaseConnection(string connectionString)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }

    public SqlConnection Open()
    {
        if (_connection == null)
        {
            _connection = new SqlConnection(_connectionString);
            _connection.Open();
        }
        else if (_connection.State != System.Data.ConnectionState.Open)
        {
            _connection.Open();
        }
        return _connection;
    }

    public SqlTransaction BeginTransaction()
    {
        var conn = Open();
        CurrentTransaction = conn.BeginTransaction();
        return CurrentTransaction;
    }

    public void Commit()
    {
        CurrentTransaction?.Commit();
        CurrentTransaction?.Dispose();
        CurrentTransaction = null;
    }

    public void Rollback()
    {
        if (CurrentTransaction != null)
        {
            try { CurrentTransaction.Rollback(); } catch { }
            CurrentTransaction.Dispose();
            CurrentTransaction = null;
        }
    }

    public SqlCommand CreateCommand(string sql)
    {
        var conn = Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        if (CurrentTransaction != null)
            cmd.Transaction = CurrentTransaction;
        return cmd;
    }

    public void Dispose()
    {
        Rollback();
        _connection?.Dispose();
        _connection = null;
    }
}
