namespace RezervaceDAL.Sql;

public class IdentityMap
{
    private readonly Dictionary<string, object> _map = new();

    public T? Get<T>(int id) where T : class
    {
        string key = $"{typeof(T).Name}_{id}";
        return _map.TryGetValue(key, out var obj) ? (T)obj : null;
    }

    public void Add<T>(int id, T entity) where T : class
    {
        string key = $"{typeof(T).Name}_{id}";
        _map[key] = entity;
    }
}
