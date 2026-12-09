namespace DAABLike
{
    /// <summary>
    /// Provides static methods for creating <see cref="Database"/> instances.
    /// </summary>
    /// <remarks>
    /// A <see cref="DatabaseProviderFactory"/> can be registered using
    /// <see cref="SetDatabaseProviderFactory"/>.
    /// On .NET Framework, if no factory has been registered, a <see cref="DatabaseProviderFactory"/> is created internally,
    /// which allows database instances to be created directly from the connection strings
    /// configured in the application's configuration file (<c>app.config</c>).
    /// On .NET, a factory must be registered before creating database instances.
    /// </remarks>
    public static class DatabaseFactory
    {
        // 複数スレッドから設定・取得されても、確認と設定が分かれないように Interlocked で更新する。
        private static volatile IDatabaseProviderFactory? _factory;

        /// <summary>
        /// Creates a <see cref="Database"/> instance using the default database configuration.
        /// </summary>
        /// <returns>A database instance.</returns>
        /// <exception cref="InvalidOperationException">On .NET, no factory has been registered.</exception>
        public static Database CreateDatabase() => GetFactory().CreateDefault();

        /// <summary>
        /// Creates a <see cref="Database"/> instance using the specified database configuration.
        /// </summary>
        /// <param name="name">The name of the database configuration to use.</param>
        /// <returns>A database instance.</returns>
        /// <exception cref="InvalidOperationException">On .NET, no factory has been registered.</exception>
        public static Database CreateDatabase(string name)
        {
            // ファクトリが未設定の場合よりも、引数の誤りを先に知らせる。
            ArgumentNullException.ThrowIfNull(name);

            return GetFactory().Create(name);
        }

        /// <summary>
        /// Sets the database provider factory to use when creating database instances.
        /// </summary>
        /// <param name="factory">The database provider factory to use.</param>
        /// <param name="throwIfSet">
        /// <see langword="true"/> to throw an exception if a factory has already been set;
        /// otherwise, <see langword="false"/> to replace the existing factory.
        /// </param>
        public static void SetDatabaseProviderFactory(DatabaseProviderFactory factory, bool throwIfSet = true)
        {
            ArgumentNullException.ThrowIfNull(factory);

            SetFactory(factory, throwIfSet);
        }

        /// <summary>
        /// Sets the delegates used to create default and named database instances.
        /// </summary>
        /// <param name="createDefaultDatabase">The delegate used to create the default database instance.</param>
        /// <param name="createNamedDatabase">The delegate used to create a database instance with the specified name.</param>
        /// <param name="throwIfSet">
        /// <see langword="true"/> to throw an exception if the database creation delegates have already been set;
        /// otherwise, <see langword="false"/> to replace the existing delegates.
        /// </param>
        public static void SetDatabases(Func<Database> createDefaultDatabase, Func<string, Database> createNamedDatabase, bool throwIfSet = true)
        {
            ArgumentNullException.ThrowIfNull(createDefaultDatabase);
            ArgumentNullException.ThrowIfNull(createNamedDatabase);

            SetFactory(new FuncFactory(createDefaultDatabase, createNamedDatabase), throwIfSet);
        }

        private sealed class FuncFactory(Func<Database> createDefaultDatabase, Func<string, Database> createNamedDatabase) : IDatabaseProviderFactory
        {
            public Database CreateDefault() => createDefaultDatabase();
            public Database Create(string name) => createNamedDatabase(name);
        }

        /// <summary>
        /// Clears the configured database creation factory or delegates.
        /// </summary>
        /// <remarks>
        /// Clears any <see cref="DatabaseProviderFactory"/> or database creation delegates
        /// previously configured through <see cref="SetDatabaseProviderFactory"/> or <see cref="SetDatabases"/>.
        /// </remarks>
        public static void ClearDatabaseProviderFactory()
        {
            _factory = null;
        }

        private static IDatabaseProviderFactory GetFactory()
        {
            var factory = _factory;
            if (factory is not null)
                return factory;

#if NETFRAMEWORK
            // 同時に作成された場合は、先に設定された方を使う。
            var created = new DatabaseProviderFactory();
            return Interlocked.CompareExchange(ref _factory, created, null) ?? created;
#else
            // .NET では app.config を読まないため、空のファクトリを作っても使えない。
            // 作成して保存すると、後から SetXxx で設定できなくなるため、保存せずに例外とする。
            throw new InvalidOperationException(
                $"No database provider factory has been set. Call {nameof(DatabaseFactory)}.{nameof(SetDatabaseProviderFactory)} or {nameof(DatabaseFactory)}.{nameof(SetDatabases)} first.");
#endif
        }

        private static void SetFactory(IDatabaseProviderFactory factory, bool throwIfSet)
        {
            if (!throwIfSet)
                _factory = factory;
            else if (Interlocked.CompareExchange(ref _factory, factory, null) is not null)
                throw new InvalidOperationException("The database provider factory has already been set.");
        }
    }
}
