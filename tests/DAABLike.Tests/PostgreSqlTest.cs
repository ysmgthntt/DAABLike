using System.Data;
using Npgsql;

namespace DAABLike.Tests
{
    // SqlClient と異なり、Npgsql はパラメーターの探索で戻り値パラメーター（RETURN_VALUE）を返さない。
    // そのため、探索したパラメーターの先頭から値を割り当てる経路を確認できる。
    public class PostgreSqlTest(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
    {
        private string ConnectionString { get; } = fixture.ConnectionString;

        [Fact]
        public void DiscoverParameters()
        {
            var db = new Database(ConnectionString, NpgsqlFactory.Instance);
            using var command = db.GetStoredProcCommand("update_test_data");
            db.DiscoverParameters(command);
            Assert.Equal(2, command.Parameters.Count);
            Assert.Equal("p_id", command.Parameters[0].ParameterName);
            Assert.Equal(ParameterDirection.Input, command.Parameters[0].Direction);
            Assert.Equal("p_value", command.Parameters[1].ParameterName);
            Assert.Equal(ParameterDirection.Input, command.Parameters[1].Direction);
        }

        [Fact]
        public void AssignParameters()
        {
            var db = new Database(ConnectionString, NpgsqlFactory.Instance);
            using var command = db.GetStoredProcCommand("update_test_data", 1, "Assigned");
            Assert.Equal(1, command.Parameters[0].Value);
            Assert.Equal("Assigned", command.Parameters[1].Value);
        }

        [Fact]
        public void AssignParametersException()
        {
            var db = new Database(ConnectionString, NpgsqlFactory.Instance);
            var ex = Assert.Throws<InvalidOperationException>(() => db.GetStoredProcCommand("update_test_data", 1));
            Assert.Equal("The number of parameter values (1) does not match the number of stored procedure parameters (2).", ex.Message);
        }

        [Fact]
        public void ExecuteNonQuery()
        {
            var db = new Database(ConnectionString, NpgsqlFactory.Instance);
            db.ExecuteNonQuery("update_test_data", 2, "Updated");
            Assert.Equal("Updated", db.ExecuteScalar(CommandType.Text, "SELECT value FROM test_table WHERE id = 2"));
        }
    }
}
