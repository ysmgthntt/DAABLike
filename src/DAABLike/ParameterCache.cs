using System.Data.Common;

namespace DAABLike
{
    internal static class ParameterCache
    {
        // 接続文字列が同じでもプロバイダーが異なればパラメーターの型が異なるため、プロバイダーの型もキーに含める。
        private readonly struct CacheKey(DbCommand command, Database database) : IEquatable<CacheKey>
        {
            private readonly Type _providerType = database.DbProviderFactory.GetType();
            private readonly string _connectionString = database.ConnectionString;
            private readonly string _commandText = command.CommandText;

            public bool Equals(CacheKey other)
                => _providerType == other._providerType
                && _connectionString == other._connectionString
                && _commandText == other._commandText;

            public override bool Equals(object? obj) => obj is CacheKey other && Equals(other);

            [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0070", Justification = "System.HashCode is not available on net35/net45.")]
            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = _providerType.GetHashCode();
                    hash = (hash * 397) ^ _connectionString.GetHashCode();
                    hash = (hash * 397) ^ _commandText.GetHashCode();
                    return hash;
                }
            }
        }

        private static DbParameter[] DiscoverAndCopyParameters(DbCommand command, Database database)
        {
            database.DiscoverParameters(command);
            var sourceParams = command.Parameters;
            var parameters = new DbParameter[sourceParams.Count];
            for (int i = 0; i < parameters.Length; i++)
                parameters[i] = (DbParameter)((ICloneable)sourceParams[i]).Clone();
            return parameters;
        }

#if !NET35
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<CacheKey, DbParameter[]> _cache = new();

        public static void DiscoverParametersWithCache(DbCommand command, Database database)
        {
            var key = new CacheKey(command, database);

            bool discovered = false;
            var cachedParameters = _cache.GetOrAdd(key, k =>
            {
                discovered = true;
                return DiscoverAndCopyParameters(command, database);
            });
            if (discovered)
                return;
            foreach (var param in cachedParameters)
                command.Parameters.Add(((ICloneable)param).Clone());
        }

        public static void Clear() => _cache.Clear();
#else
        private static readonly Dictionary<CacheKey, DbParameter[]> _cache = new();
        private static readonly ReaderWriterLockSlim _lock = new();

        public static void DiscoverParametersWithCache(DbCommand command, Database database)
        {
            var key = new CacheKey(command, database);

            DbParameter[]? cachedParameters;

            _lock.EnterReadLock();
            try
            {
                _cache.TryGetValue(key, out cachedParameters);
            }
            finally
            {
                _lock.ExitReadLock();
            }

            // ロック時間を最小にするため、外側で処理する。
            if (cachedParameters is not null)
            {
                foreach (var param in cachedParameters)
                    command.Parameters.Add(((ICloneable)param).Clone());
                return;
            }

            // 複数スレッドで同じキーのパラメータを取得する可能性があるが、そのうちどれかをキャッシュすれば問題ない。
            cachedParameters = DiscoverAndCopyParameters(command, database);

            _lock.EnterWriteLock();
            try
            {
                _cache[key] = cachedParameters;
            }
            finally
            {
                _lock.ExitWriteLock();
            }
        }

        public static void Clear()
        {
            _lock.EnterWriteLock();
            try
            {
                _cache.Clear();
            }
            finally
            {
                _lock.ExitWriteLock();
            }
        }
#endif
    }
}
