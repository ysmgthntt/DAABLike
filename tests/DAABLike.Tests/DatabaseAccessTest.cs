using System.Data;
using System.Data.Common;
#if !NET35
using Microsoft.Data.SqlClient;
#else
using System.Data.SqlClient;
#endif

namespace DAABLike.Tests
{
    public partial class DatabaseAccessTest
#if !NET35
        (SqlServerFixture fixture) : IClassFixture<SqlServerFixture>
#else
        : IUseFixture<DAABLike.Tests.Net35.SqlServerFixture>
#endif
    {
#if !NET35
        private string ConnectionString { get; } = fixture.ConnectionString;
#else
        private string ConnectionString { get; set; } = "";
        public void SetFixture(DAABLike.Tests.Net35.SqlServerFixture fixture)
        {
            ConnectionString = fixture.ConnectionString;
        }
#endif

        private static void AssertGetTestTableDataParameters(DbCommand command)
        {
            Assert.Equal(3, command.Parameters.Count);
            var param = command.Parameters[0];
            Assert.Equal(ParameterDirection.ReturnValue, param.Direction);
            param = command.Parameters[1];
            Assert.Equal("@FromId", param.ParameterName);
            Assert.Equal(DbType.Int32, param.DbType);
            Assert.Equal(ParameterDirection.Input, param.Direction);
            param = command.Parameters[2];
            Assert.Equal("@ToId", param.ParameterName);
            Assert.Equal(DbType.Int32, param.DbType);
            Assert.Equal(ParameterDirection.Input, param.Direction);
        }

        [Fact]
        public void DiscoverParameters()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var command = new SqlCommand("GetTestTableData");
            command.CommandType = CommandType.StoredProcedure;
            db.DiscoverParameters(command);
            AssertGetTestTableDataParameters(command);
        }

        [Fact]
        public void DiscoverParametersException()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            Assert.Throws<ArgumentNullException>("command", () => db.DiscoverParameters(null!));
        }

        // CommandBuilder を提供しない（パラメーター探索に対応しない）プロバイダー。
        private sealed class NoCommandBuilderFactory : DbProviderFactory
        {
            public override DbConnection? CreateConnection() => SqlClientFactory.Instance.CreateConnection();
            public override DbCommand? CreateCommand() => SqlClientFactory.Instance.CreateCommand();
        }

        [Fact]
        public void DiscoverParametersNotSupported()
        {
            var db = new Database(ConnectionString, new NoCommandBuilderFactory());
            // 2 回目以降は初回の判定結果が使われる。
            Assert.False(db.SupportsParameterDiscovery);
            Assert.False(db.SupportsParameterDiscovery);

            using var command = db.GetStoredProcCommand("GetTestTableData");
            Assert.Throws<NotSupportedException>(() => db.DiscoverParameters(command));
            Assert.Throws<NotSupportedException>(() => db.DiscoverParameters(command));
        }

        //

        [Fact]
        public void GetStoredProcCommand()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var command = db.GetStoredProcCommand("GetTestTableData", 2, 5);
            Assert.Equal("GetTestTableData", command.CommandText);
            Assert.Equal(CommandType.StoredProcedure, command.CommandType);

            AssertGetTestTableDataParameters(command);
            var param = command.Parameters[1];
            Assert.Equal(2, param.Value);
            param = command.Parameters[2];
            Assert.Equal(5, param.Value);

        }

        [Fact]
        public void GetStoredProcCommandException()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            Assert.Throws<ArgumentNullException>("storedProcedureName", () => db.GetStoredProcCommand(null!, 2, 5));
            Assert.Throws<ArgumentException>("storedProcedureName", () => db.GetStoredProcCommand("", 2, 5));
        }

        [Fact]
        public void AssignParameters()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var command = new SqlCommand("GetTestTableData");
            command.CommandType = CommandType.StoredProcedure;
            db.AssignParameters(command, [1, 4]);

            AssertGetTestTableDataParameters(command);
            var param = command.Parameters[1];
            Assert.Equal(1, param.Value);
            param = command.Parameters[2];
            Assert.Equal(4, param.Value);
        }

        [Fact]
        public void AssignParametersNullValue()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var command = new SqlCommand("GetTestTableData");
            command.CommandType = CommandType.StoredProcedure;
            db.AssignParameters(command, [1, null]);

            AssertGetTestTableDataParameters(command);
            var param = command.Parameters[1];
            Assert.Equal(1, param.Value);
            param = command.Parameters[2];
            Assert.Equal(DBNull.Value, param.Value);
        }

        [Fact]
        public void AssignParametersException()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var command = new SqlCommand("GetTestTableData");
            command.CommandType = CommandType.StoredProcedure;
            Assert.Throws<ArgumentNullException>("command", () => db.AssignParameters(null!, null!));
            Assert.Throws<ArgumentNullException>("parameterValues", () => db.AssignParameters(command, null!));
            var ex = Assert.Throws<InvalidOperationException>(() => db.AssignParameters(command, [1, 2, 3]));
            Assert.Equal("The number of parameter values (3) does not match the number of stored procedure parameters (2).", ex.Message);
        }

        [Fact]
        public void AssignParametersNotStoredProcedure()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var command = new SqlCommand("GetTestTableData");
            command.CommandType = CommandType.Text;
            var ex = Assert.Throws<InvalidOperationException>(() => db.AssignParameters(command, [1, 4]));
            Assert.Equal("The command type must be StoredProcedure.", ex.Message);
            // パラメーターは追加されない。
            Assert.Empty(command.Parameters);
        }

        [Fact]
        public void AssignParametersTwice()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var command = new SqlCommand("GetTestTableData");
            command.CommandType = CommandType.StoredProcedure;
            db.AssignParameters(command, [1, 4]);
            var ex = Assert.Throws<InvalidOperationException>(() => db.AssignParameters(command, [1, 4]));
            Assert.Equal("The command already has parameters.", ex.Message);
            // The parameters assigned first are kept.
            AssertGetTestTableDataParameters(command);
        }

        [Fact]
        public void GetStoredProcCommandWithSourceColumns()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var command = db.GetStoredProcCommandWithSourceColumns("GetTestTableData", "SourceColumn1", "SourceColumn2");
            Assert.Equal("GetTestTableData", command.CommandText);
            Assert.Equal(CommandType.StoredProcedure, command.CommandType);
            Assert.Null(command.Connection);

            AssertGetTestTableDataParameters(command);
            var param = command.Parameters[1];
            Assert.Equal("SourceColumn1", param.SourceColumn);
            param = command.Parameters[2];
            Assert.Equal("SourceColumn2", param.SourceColumn);
        }

        [Fact]
        public void GetStoredProcCommandWithSourceColumnsException()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            Assert.Throws<ArgumentNullException>("storedProcedureName", () => db.GetStoredProcCommandWithSourceColumns(null!));
            Assert.Throws<ArgumentException>("storedProcedureName", () => db.GetStoredProcCommandWithSourceColumns(""));
            Assert.Throws<ArgumentNullException>("sourceColumns", () => db.GetStoredProcCommandWithSourceColumns("test", (string[])null!));
            // GetTestTableData has two input parameters.
            var ex = Assert.Throws<InvalidOperationException>(() => db.GetStoredProcCommandWithSourceColumns("GetTestTableData", "SourceColumn1"));
            Assert.Equal("The number of source columns (1) does not match the number of input parameters (2).", ex.Message);
            ex = Assert.Throws<InvalidOperationException>(() => db.GetStoredProcCommandWithSourceColumns("GetTestTableData", "SourceColumn1", "SourceColumn2", "SourceColumn3"));
            Assert.Equal("The number of source columns (3) does not match the number of input parameters (2).", ex.Message);
        }

        /// <summary>
        /// Delegates to SqlClient and records the last created connection.
        /// </summary>
        private sealed class ConnectionRecordingFactory : DbProviderFactory
        {
            public int CreatedConnectionCount { get; private set; }

            public DbConnection? LastConnection { get; private set; }

            // 接続を作ったときに呼ばれる処理。接続のイベントを購読する場合などに使う。
            public Action<DbConnection>? ConnectionCreated { get; set; }

            public override DbConnection CreateConnection()
            {
                var connection = new SqlConnection();
                CreatedConnectionCount++;
                LastConnection = connection;
                ConnectionCreated?.Invoke(connection);
                return connection;
            }

            public override DbCommand CreateCommand() => new SqlCommand();

            public override DbCommandBuilder CreateCommandBuilder() => new SqlCommandBuilder();

            public override DbDataAdapter CreateDataAdapter() => new SqlDataAdapter();
        }
    }
}
