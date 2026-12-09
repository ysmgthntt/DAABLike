using System.Data;
using System.Data.Common;
#if !NET35
using Microsoft.Data.SqlClient;
#else
using System.Data.SqlClient;
#endif

namespace DAABLike.Tests
{
    partial class DatabaseAccessTest
    {
        [Fact]
        public void ParameterCacheHit()
        {
            var factory = new ConnectionRecordingFactory();
            var db = new Database(CreateUniqueConnectionString(), factory);

            // First call: the parameters are discovered from the database.
            using (var command = db.GetStoredProcCommand("GetTestTableData", 1, 2))
            {
                Assert.Equal(1, factory.CreatedConnectionCount);
                AssertGetTestTableDataParameters(command);
            }

            // Second call: the cached parameters are used without connecting.
            using (var command = db.GetStoredProcCommand("GetTestTableData", 1, 2))
            {
                Assert.Equal(1, factory.CreatedConnectionCount);
                AssertGetTestTableDataParameters(command);
            }
        }

        [Fact]
        public void ParameterCacheClear()
        {
            var factory = new ConnectionRecordingFactory();
            var db = new Database(CreateUniqueConnectionString(), factory);
            db.GetStoredProcCommand("GetTestTableData", 1, 2).Dispose();
            Assert.Equal(1, factory.CreatedConnectionCount);

            Database.ClearParameterCache();

            using var command = db.GetStoredProcCommand("GetTestTableData", 1, 2);
            Assert.Equal(2, factory.CreatedConnectionCount);
            AssertGetTestTableDataParameters(command);
        }

        [Fact]
        public void ParameterCacheSeparatedByCommandText()
        {
            var factory = new ConnectionRecordingFactory();
            var db = new Database(CreateUniqueConnectionString(), factory);
            db.GetStoredProcCommand("GetTestTableData", 1, 2).Dispose();

            using var command = db.GetStoredProcCommand("GetTestData", 1);
            Assert.Equal(2, factory.CreatedConnectionCount);
            AssertGetTestDataParameters(command);
        }

        [Fact]
        public void ParameterCacheSeparatedByConnectionString()
        {
            var factory = new ConnectionRecordingFactory();
            new Database(CreateUniqueConnectionString(), factory).GetStoredProcCommand("GetTestTableData", 1, 2).Dispose();

            var db = new Database(CreateUniqueConnectionString(), factory);
            using var command = db.GetStoredProcCommand("GetTestTableData", 1, 2);
            Assert.Equal(2, factory.CreatedConnectionCount);
            AssertGetTestTableDataParameters(command);
        }

        [Fact]
        public void ParameterCacheSeparatedByProvider()
        {
            var connectionString = CreateUniqueConnectionString();

            // Cache the parameters with SqlClientFactory.
            var sqlClientDb = new Database(connectionString, SqlClientFactory.Instance);
            sqlClientDb.GetStoredProcCommand("GetTestData", 1).Dispose();

            // Same connection string, different provider: the parameters must be discovered again.
            var factory = new ConnectionRecordingFactory();
            var db = new Database(connectionString, factory);
            using (var command = db.GetStoredProcCommand("GetTestData", 1))
            {
                Assert.Equal(1, factory.CreatedConnectionCount);
                AssertGetTestDataParameters(command);
            }

            // Second call with the same provider: the cached parameters are used.
            using (var command = db.GetStoredProcCommand("GetTestData", 1))
            {
                Assert.Equal(1, factory.CreatedConnectionCount);
                AssertGetTestDataParameters(command);
            }
        }

        [Fact]
        public void ParameterCacheReturnsIndependentParameters()
        {
            var db = new Database(CreateUniqueConnectionString(), SqlClientFactory.Instance);

            // Changes to the parameters of a command must not leak into the cache,
            // whether the command got them by discovery (first call) or from the cache (second call).
            using (var discovered = db.GetStoredProcCommand("GetTestTableData", 1, 2))
                discovered.Parameters[1].SourceColumn = "Discovered";
            using (var cached = db.GetStoredProcCommand("GetTestTableData", 1, 2))
            {
                Assert.Equal("", cached.Parameters[1].SourceColumn);
                cached.Parameters[1].SourceColumn = "Cached";
            }
            using (var command = db.GetStoredProcCommand("GetTestTableData", 1, 2))
                Assert.Equal("", command.Parameters[1].SourceColumn);
        }

        [Fact]
        public void ParameterCacheConcurrentMiss()
        {
            const int threadCount = 8;
            using var factory = new ConcurrentDiscoveryFactory(threadCount);
            var db = new Database(CreateUniqueConnectionString(), factory);

            // ファクトリーは全スレッドがそろうまでパラメーターの探索を待たせるため、各スレッドは同時にキャッシュミスする。
            // 何スレッドが探索するかは実装次第なので、結果だけを検証する。
            var commands = new DbCommand?[threadCount];
            RunConcurrently(threadCount, i => commands[i] = db.GetStoredProcCommand("GetTestTableData", 1, 2));

            int discoveryCount = factory.CreatedConnectionCount;
            Assert.InRange(discoveryCount, 1, threadCount);
            foreach (var command in commands)
            {
                using (command)
                    AssertGetTestTableDataParameters(command!);
            }

            // After the race, one of the discovered results remains in the cache.
            using (var command = db.GetStoredProcCommand("GetTestTableData", 1, 2))
            {
                Assert.Equal(discoveryCount, factory.CreatedConnectionCount);
                AssertGetTestTableDataParameters(command);
            }
        }

        [Fact]
        public void ParameterCacheConcurrentStress()
        {
            // 複数のキーの読み書きと Clear を並行して実行し、キャッシュが壊れないことを確認する。
            // ロックの不備は書き込みが重なったときにしか表に出ないため、DB にアクセスしないプロバイダーで探索を一瞬で終わらせ、
            // 書き込みを頻繁に重ねる。結果はタイミング次第で、ロックを外した実装でも 1 回で検出できるのは半分程度。
            // ClearParameterCache はすべてのテストのキャッシュを消去する。
            // キャッシュを使うテストはすべてこのクラスにあり、順番に実行されるため問題ない。
            var databases = Enumerable.Range(0, 10)
                .Select(i => new Database("Database" + i, InstantDiscoveryFactory.Instance))
                .ToArray();
            string[] procedureNames = ["ProcedureA", "ProcedureB", "ProcedureC"];
            RunConcurrently(8, threadIndex =>
            {
                for (int i = 0; i < 10000; i++)
                {
                    // 同じ瞬間に各スレッドが別のキーを書き込むように、スレッドごとに開始位置を大きくずらす。
                    int n = threadIndex * 1000 + i;
                    if (n % 10 == 0)
                    {
                        Database.ClearParameterCache();
                        continue;
                    }

                    var procedureName = procedureNames[n % procedureNames.Length];
                    var db = databases[n / procedureNames.Length % databases.Length];
                    using var command = db.GetStoredProcCommand(procedureName, 1);
                    Assert.Equal(2, command.Parameters.Count);
                    Assert.Equal("@" + procedureName, command.Parameters[1].ParameterName);
                }
            });
        }

        // ほかのテストとキャッシュのエントリーを共有しないように、呼び出しごとに一意の接続文字列を返す。
        private string CreateUniqueConnectionString()
            => new SqlConnectionStringBuilder(ConnectionString) { ApplicationName = Guid.NewGuid().ToString() }.ConnectionString;

        private static void RunConcurrently(int threadCount, Action<int> action)
        {
            var errors = new Exception?[threadCount];
            // キャッシュが壊れると無限ループすることがあるため、バックグラウンドスレッドにしてタイムアウトで失敗させる。
            var threads = Enumerable.Range(0, threadCount).Select(i => new Thread(() =>
            {
                try
                {
                    action(i);
                }
                catch (Exception ex)
                {
                    errors[i] = ex;
                }
            }) { IsBackground = true }).ToArray();

            foreach (var thread in threads)
                thread.Start();
            foreach (var thread in threads)
            {
                if (!thread.Join(TimeSpan.FromSeconds(30)))
                    throw new TimeoutException("A thread did not finish in time.");
            }

            foreach (var error in errors)
            {
                if (error is not null)
                    throw new InvalidOperationException("A thread failed.", error);
            }
        }

        private static void AssertGetTestDataParameters(DbCommand command)
        {
            Assert.Equal(2, command.Parameters.Count);
            Assert.Equal(ParameterDirection.ReturnValue, command.Parameters[0].Direction);
            AssertInputParameter(command.Parameters[1], "@Id", DbType.Int32);
        }

        private static void AssertInputParameter(DbParameter param, string name, DbType dbType)
        {
            Assert.Equal(name, param.ParameterName);
            Assert.Equal(dbType, param.DbType);
            Assert.Equal(ParameterDirection.Input, param.Direction);
        }

        // SqlClient に委譲し、指定した数のスレッドがそろうまで接続の作成を待たせるプロバイダー。
        private sealed class ConcurrentDiscoveryFactory(int participants) : DbProviderFactory, IDisposable
        {
            private readonly ManualResetEvent _allArrived = new(false);
            private int _createdConnectionCount;

            public int CreatedConnectionCount => _createdConnectionCount;

            public override DbConnection CreateConnection()
            {
                if (Interlocked.Increment(ref _createdConnectionCount) == participants)
                    _allArrived.Set();
                // 実装が 1 スレッドだけに探索させる場合などは全員そろわないため、失敗させずにタイムアウト後に進める。
                _allArrived.WaitOne(TimeSpan.FromSeconds(2));
                return new SqlConnection();
            }

            public override DbCommand CreateCommand() => new SqlCommand();

            public override DbCommandBuilder CreateCommandBuilder() => new SqlCommandBuilder();

            public void Dispose() => _allArrived.Close();
        }

        // DB にアクセスせず、CommandText から「@<CommandText>」という入力パラメーターを 1 つ即座に返すプロバイダー。
        private sealed class InstantDiscoveryFactory : DbProviderFactory
        {
            public static readonly InstantDiscoveryFactory Instance = new();

            public override DbConnection CreateConnection() => new InstantDiscoveryConnection();

            public override DbCommand CreateCommand() => new InstantDiscoveryCommand();

            public override DbCommandBuilder CreateCommandBuilder() => new InstantDiscoveryCommandBuilder();
        }

        // 開いても何もしない接続。
        private sealed class InstantDiscoveryConnection : DbConnection
        {
            private ConnectionState _state;

            // net では set に [AllowNull] が付いているが、テストでは null を設定しないため合わせない。
#pragma warning disable CS8765
            public override string ConnectionString { get; set; } = "";
#pragma warning restore CS8765
            public override string Database => "";
            public override string DataSource => "";
            public override string ServerVersion => "";
            public override ConnectionState State => _state;

            public override void Open() => _state = ConnectionState.Open;
            public override void Close() => _state = ConnectionState.Closed;
            public override void ChangeDatabase(string databaseName) => throw new NotSupportedException();
            protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => throw new NotSupportedException();
            protected override DbCommand CreateDbCommand() => new InstantDiscoveryCommand();
        }

        // 実行できないコマンド。パラメーターのコレクションは SqlCommand のものを借りる。
        private sealed class InstantDiscoveryCommand : DbCommand
        {
            private readonly SqlCommand _parameterHolder = new();

            // net では set に [AllowNull] が付いているが、テストでは null を設定しないため合わせない。
#pragma warning disable CS8765
            public override string CommandText { get; set; } = "";
#pragma warning restore CS8765
            public override int CommandTimeout { get; set; }
            public override CommandType CommandType { get; set; }
            public override bool DesignTimeVisible { get; set; }
            public override UpdateRowSource UpdatedRowSource { get; set; }
            protected override DbConnection? DbConnection { get; set; }
            protected override DbTransaction? DbTransaction { get; set; }
            protected override DbParameterCollection DbParameterCollection => _parameterHolder.Parameters;

            public override void Cancel() { }
            public override void Prepare() { }
            public override int ExecuteNonQuery() => throw new NotSupportedException();
            public override object ExecuteScalar() => throw new NotSupportedException();
            protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => throw new NotSupportedException();
            protected override DbParameter CreateDbParameter() => new SqlParameter();

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                    _parameterHolder.Dispose();
                base.Dispose(disposing);
            }
        }

        private sealed class InstantDiscoveryCommandBuilder : DbCommandBuilder
        {
            // Database が探索に使うメソッド。
            public static void DeriveParameters(InstantDiscoveryCommand command)
            {
                command.Parameters.Add(new SqlParameter("@RETURN_VALUE", SqlDbType.Int) { Direction = ParameterDirection.ReturnValue });
                command.Parameters.Add(new SqlParameter("@" + command.CommandText, SqlDbType.Int));
            }

            protected override void ApplyParameterInfo(DbParameter parameter, DataRow row, StatementType statementType, bool whereClause) { }
            protected override string GetParameterName(int parameterOrdinal) => "@p" + parameterOrdinal;
            protected override string GetParameterName(string parameterName) => "@" + parameterName;
            protected override string GetParameterPlaceholder(int parameterOrdinal) => "@p" + parameterOrdinal;
            protected override void SetRowUpdatingHandler(DbDataAdapter adapter) { }
        }
    }
}
