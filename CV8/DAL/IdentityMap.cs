using System.Collections.Generic;

namespace RezervaceMistnosti
{
    public class IdentityMap
    {
        private readonly Dictionary<string, object> _map = new Dictionary<string, object>();

        public T Get<T>(int id) where T : class
        {
            string key = $"{typeof(T).Name}_{id}";
            return _map.TryGetValue(key, out var obj) ? (T)obj : null;
        }

        public void Add<T>(int id, T entity) where T : class
        {
            string key = $"{typeof(T).Name}_{id}";
            if (!_map.ContainsKey(key))
            {
                _map.Add(key, entity);
            }
        }
    }
}