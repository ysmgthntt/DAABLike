using System.Data;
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
        public async Task ParameterCache()
        {
            void DoWork()
            {
                var db = new Database(ConnectionString, SqlClientFactory.Instance);
                var rand = new Random();
                for (int i = 0; i < 3000; i++)
                {
                    using var command = new SqlCommand();
                    command.CommandType = CommandType.StoredProcedure;

                    var num = rand.Next(10);
                    if (num == 0)
                    {
                        Database.ClearParameterCache();
                    }
                    else if (num >= 1 && num <= 3)
                    {
                        command.CommandText = "GetTestTableData";
                        db.AssignParameters(command, [1, 2]);
                        Assert.Equal("@FromId", command.Parameters[1].ParameterName);
                        Assert.Equal(SqlDbType.Int, command.Parameters[1].SqlDbType);
                        Assert.Equal("@ToId", command.Parameters[2].ParameterName);
                        Assert.Equal(SqlDbType.Int, command.Parameters[2].SqlDbType);
                    }
                    else if (num >= 4 && num <= 6)
                    {
                        command.CommandText = "GetTestData";
                        db.AssignParameters(command, [2]);
                        Assert.Equal("@Id", command.Parameters[1].ParameterName);
                        Assert.Equal(SqlDbType.Int, command.Parameters[1].SqlDbType);
                    }
                    else
                    {
                        command.CommandText = "UpdateNonQueryTableData";
                        db.AssignParameters(command, [1, "test"]);
                        Assert.Equal("@Id", command.Parameters[1].ParameterName);
                        Assert.Equal(SqlDbType.Int, command.Parameters[1].SqlDbType);
                        Assert.Equal("@Value", command.Parameters[2].ParameterName);
                        Assert.Equal(SqlDbType.NVarChar, command.Parameters[2].SqlDbType);
                    }
                }
            }

            Task[] tasks = new Task[50];
            for (int i = 0; i < tasks.Length; i++)
                tasks[i] = Task.Run(DoWork, TestContext.Current.CancellationToken);

            await Task.WhenAll(tasks);
        }

        [Fact]
        public void ParameterCacheSeparatedByProvider()
        {
            // Cache the parameters with SqlClientFactory.
            var sqlClientDb = new Database(ConnectionString, SqlClientFactory.Instance);
            sqlClientDb.GetStoredProcCommand("GetTestData", 1).Dispose();

            // Same connection string, different provider: the parameters must be discovered again.
            var factory = new ConnectionRecordingFactory();
            var db = new Database(ConnectionString, factory);
            using (var command = db.GetStoredProcCommand("GetTestData", 1))
            {
                Assert.Equal(1, factory.CreatedConnectionCount);
                Assert.Equal("@Id", command.Parameters[1].ParameterName);
            }

            // Second call with the same provider: the cached parameters are used.
            using (var command = db.GetStoredProcCommand("GetTestData", 1))
            {
                Assert.Equal(1, factory.CreatedConnectionCount);
                Assert.Equal("@Id", command.Parameters[1].ParameterName);
            }
        }
    }
}
