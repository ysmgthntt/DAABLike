#if !NET35
using Microsoft.Data.SqlClient;
#else
using System.Data.SqlClient;
#endif

namespace DAABLike.Tests
{
    // DatabaseFactory は static な状態を持つため、各テストの最初で ClearDatabaseProviderFactory を呼んで初期化する。
    // 同じクラスのテストは順番に実行される（xunit の既定の動き）前提で、テスト同士は干渉しない。
    // xunit.runner.json で同じクラスのテストも並列に実行する設定にした場合は、並列化を禁止したコレクションに入れる必要がある。
    public class DatabaseFactoryTest
    {
        [Fact]
        public void CreateDatabaseWithoutFactory()
        {
            DatabaseFactory.ClearDatabaseProviderFactory();
#if NET
            // .NET では app.config を読まないため、未設定の場合は例外になる。
            Assert.Throws<InvalidOperationException>(DatabaseFactory.CreateDatabase);
            Assert.Throws<InvalidOperationException>(() => DatabaseFactory.CreateDatabase(""));
            Assert.Throws<InvalidOperationException>(() => DatabaseFactory.CreateDatabase("name"));
            // 未設定で失敗した後でも、throwIfSet: true で設定できる。
            DatabaseFactory.SetDatabases(CreateDefaultDatabase, CreateNamedDatabase);
            Assert.Equal("test", DatabaseFactory.CreateDatabase().ConnectionString);
#else
            // .NET Framework では、未設定の場合は app.config から作られる。
            var db = DatabaseFactory.CreateDatabase();
            Assert.Equal("default", db.ConnectionString);
            Assert.Equal(System.Data.SqlClient.SqlClientFactory.Instance, db.DbProviderFactory);
            DatabaseFactory.ClearDatabaseProviderFactory();
            db = DatabaseFactory.CreateDatabase("NamedConnection");
            Assert.Equal("named", db.ConnectionString);
            Assert.Equal(System.Data.Odbc.OdbcFactory.Instance, db.DbProviderFactory);
            // app.config から作られたファクトリーは保存されるため、その後は throwIfSet: true で設定できない。
            Assert.Throws<InvalidOperationException>(() => DatabaseFactory.SetDatabases(CreateDefaultDatabase, CreateNamedDatabase));
#endif
        }

        [Fact]
        public void CreateDatabaseException()
        {
            DatabaseFactory.ClearDatabaseProviderFactory();
            // ファクトリーが未設定でも、引数の誤りを先に知らせる。
            Assert.Throws<ArgumentNullException>("name", () => DatabaseFactory.CreateDatabase(null!));
        }

        [Fact]
        public void SetDatabases()
        {
            DatabaseFactory.ClearDatabaseProviderFactory();
            DatabaseFactory.SetDatabases(CreateDefaultDatabase, CreateNamedDatabase);
            Assert.Equal("test", DatabaseFactory.CreateDatabase().ConnectionString);
            Assert.Equal("Test1Connection", DatabaseFactory.CreateDatabase("Test1").ConnectionString);
            Assert.Equal("Test2Connection", DatabaseFactory.CreateDatabase("Test2").ConnectionString);
        }

        [Fact]
        public void SetDatabasesException()
        {
            DatabaseFactory.ClearDatabaseProviderFactory();
            Assert.Throws<ArgumentNullException>("createDefaultDatabase", () => DatabaseFactory.SetDatabases(null!, null!));
            Assert.Throws<ArgumentNullException>("createNamedDatabase", () => DatabaseFactory.SetDatabases(CreateDefaultDatabase, null!));
        }

        [Fact]
        public void SetDatabasesThrowIfSet()
        {
            DatabaseFactory.ClearDatabaseProviderFactory();
            DatabaseFactory.SetDatabases(CreateDefaultDatabase, CreateNamedDatabase);
            Assert.Throws<InvalidOperationException>(() => DatabaseFactory.SetDatabases(CreateDefaultDatabase, CreateNamedDatabase));
            // throwIfSet: false なら、既定と名前付きの両方を上書きできる。
            DatabaseFactory.SetDatabases(
                () => new Database("overwritten", SqlClientFactory.Instance),
                name => new Database(name + "Overwritten", SqlClientFactory.Instance),
                false);
            Assert.Equal("overwritten", DatabaseFactory.CreateDatabase().ConnectionString);
            Assert.Equal("Test1Overwritten", DatabaseFactory.CreateDatabase("Test1").ConnectionString);
        }

        [Fact]
        public void SetDatabaseProviderFactory()
        {
            DatabaseFactory.ClearDatabaseProviderFactory();
            DatabaseFactory.SetDatabaseProviderFactory(CreateProviderFactory("testtest"));
            Assert.Equal("testtest", DatabaseFactory.CreateDatabase().ConnectionString);
            Assert.Equal("Test3Connection", DatabaseFactory.CreateDatabase("Test3").ConnectionString);
            Assert.Equal("Test4Connection", DatabaseFactory.CreateDatabase("Test4").ConnectionString);
        }

        [Fact]
        public void SetDatabaseProviderFactoryException()
        {
            DatabaseFactory.ClearDatabaseProviderFactory();
            Assert.Throws<ArgumentNullException>("factory", () => DatabaseFactory.SetDatabaseProviderFactory(null!));
        }

        [Fact]
        public void SetDatabaseProviderFactoryThrowIfSet()
        {
            DatabaseFactory.ClearDatabaseProviderFactory();
            DatabaseFactory.SetDatabaseProviderFactory(CreateProviderFactory("testtest"));
            Assert.Throws<InvalidOperationException>(() => DatabaseFactory.SetDatabaseProviderFactory(CreateProviderFactory("testtest")));
            // SetDatabases とは設定先を共有しているため、どちらで設定済みでも例外になる。
            Assert.Throws<InvalidOperationException>(() => DatabaseFactory.SetDatabases(CreateDefaultDatabase, CreateNamedDatabase));
            // throwIfSet: false なら、既定と名前付きの両方を上書きできる。
            DatabaseFactory.SetDatabaseProviderFactory(CreateProviderFactory("overwritten", "Overwritten"), false);
            Assert.Equal("overwritten", DatabaseFactory.CreateDatabase().ConnectionString);
            Assert.Equal("Test3Overwritten", DatabaseFactory.CreateDatabase("Test3").ConnectionString);
        }

        private static Database CreateDefaultDatabase()
            => new Database("test", SqlClientFactory.Instance);

        private static Database CreateNamedDatabase(string name)
            => name switch
            {
                "Test1" => new Database("Test1Connection", SqlClientFactory.Instance),
                "Test2" => new Database("Test2Connection", SqlClientFactory.Instance),
                _ => throw new ArgumentException("name", nameof(name))
            };

        // 名前付きの接続文字列は「名前 + namedSuffix」になる（既定では Test3Connection など）。
        private static DatabaseProviderFactory CreateProviderFactory(string defaultConnectionString, string namedSuffix = "Connection")
            => DatabaseProviderFactory.Builder()
                .RegisterDefault(defaultConnectionString, SqlClientFactory.Instance)
                .Register("Test3", "Test3" + namedSuffix, SqlClientFactory.Instance)
                .Register("Test4", "Test4" + namedSuffix, SqlClientFactory.Instance)
                .Build();
    }
}
