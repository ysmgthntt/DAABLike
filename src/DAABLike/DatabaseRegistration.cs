using System.Data.Common;

namespace DAABLike
{
    internal sealed class DatabaseRegistration
    {
        private readonly string _connectionString;
        private readonly string? _providerInvariantName;
        // 複数スレッドから取得されても、初期化済みの Database として公開されるよう volatile にする。
        private volatile Database? _database;

        public DatabaseRegistration(string connectionString, string providerInvariantName)
        {
            _connectionString = connectionString;
            _providerInvariantName = providerInvariantName;
        }

        public DatabaseRegistration(string connectionString, DbProviderFactory dbProviderFactory)
        {
            _connectionString = connectionString;
            _database = new Database(connectionString, dbProviderFactory);
        }

        internal Database GetDatabase(string name)
        {
            var database = _database;
            if (database is not null)
                return database;

            // app.config の接続文字列は providerName を省略できるため、ここで確認する。
            if (_providerInvariantName is not { Length: > 0 } providerInvariantName)
                throw new InvalidOperationException($"The connection string '{name}' does not specify a provider name.");

            var dbProviderFactory = DbProviderFactories.GetFactory(providerInvariantName);
            // 同時に作成された場合は、先に設定された方を使う。
            var created = new Database(_connectionString, dbProviderFactory);
            return Interlocked.CompareExchange(ref _database, created, null) ?? created;
        }
    }
}
