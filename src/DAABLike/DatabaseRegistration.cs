using System.Data.Common;

namespace DAABLike
{
    internal sealed class DatabaseRegistration
    {
        private readonly string _connectionString;
        private readonly string? _providerInvariantName;
        private Database? _database;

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
            if (_database is not null)
                return _database;

            // app.config の接続文字列は providerName を省略できるため、ここで確認する。
            if (_providerInvariantName is not { Length: > 0 } providerInvariantName)
                throw new InvalidOperationException($"The connection string '{name}' does not specify a provider name.");

            var dbProviderFactory = DbProviderFactories.GetFactory(providerInvariantName);
            return _database = new Database(_connectionString, dbProviderFactory);
        }
    }
}
