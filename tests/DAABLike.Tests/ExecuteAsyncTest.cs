using Microsoft.Data.SqlClient;
using System.Data;
using System.Data.Common;
using System.Diagnostics;

namespace DAABLike.Tests
{
    partial class DatabaseAccessTest
    {
        // テスト名の末尾と「// 1」などのコメントの番号は、確認するオーバーロードを表す。
        // ExecuteNonQueryAsync / ExecuteReaderAsync / ExecuteScalarAsync で共通。
        // 1〜6 は同期版（ExecuteTest.cs）と同じ並びで、トークンを受け取る。7・8 はトークンを受け取らない。
        // Database.cs に書かれている順とは異なる。
        //   1: (command, cancellationToken)
        //   2: (command, transaction, cancellationToken)
        //   3: (storedProcedureName, cancellationToken, parameterValues)
        //   4: (transaction, storedProcedureName, cancellationToken, parameterValues)
        //   5: (commandType, commandText, cancellationToken)
        //   6: (transaction, commandType, commandText, cancellationToken)
        //   7: (storedProcedureName, parameterValues)
        //   8: (transaction, storedProcedureName, parameterValues)

        [Fact]
        public async Task ExecuteNonQueryAsync1()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var command = new SqlCommand("UPDATE NonQueryAsyncTest SET Value = 'Val1Update' WHERE Id = 1");
            var result = await db.ExecuteNonQueryAsync(command, TestContext.Current.CancellationToken);
            Assert.Equal(1, result);
            using var dr = await db.ExecuteReaderAsync(CommandType.Text, "SELECT * FROM NonQueryAsyncTest WHERE Id = 1", TestContext.Current.CancellationToken);
            await dr.ReadAsync(TestContext.Current.CancellationToken);
            Assert.Equal("Val1Update", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task ExecuteNonQueryAsync2()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            using var trans = connection.BeginTransaction();
            using var command = new SqlCommand("UPDATE NonQueryAsyncTest SET Value = 'Val2Update' WHERE Id = 2");
            var result = await db.ExecuteNonQueryAsync(command, trans, TestContext.Current.CancellationToken);
            Assert.Equal(1, result);
            using (var dr = await db.ExecuteReaderAsync(trans, CommandType.Text, "SELECT * FROM NonQueryAsyncTest WHERE Id = 2", TestContext.Current.CancellationToken))
            {
                await dr.ReadAsync(TestContext.Current.CancellationToken);
                Assert.Equal("Val2Update", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
            }
            trans.Rollback();
            using (var dr = await db.ExecuteReaderAsync(CommandType.Text, "SELECT * FROM NonQueryAsyncTest WHERE Id = 2", TestContext.Current.CancellationToken))
            {
                await dr.ReadAsync(TestContext.Current.CancellationToken);
                Assert.Equal("Val2", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
            }
        }

        [Fact]
        public async Task ExecuteNonQueryAsync3()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            var result = await db.ExecuteNonQueryAsync("UpdateNonQueryAsyncData", TestContext.Current.CancellationToken, 3, "Val3Update");
            Assert.Equal(1, result);
            using var dr = await db.ExecuteReaderAsync(CommandType.Text, "SELECT * FROM NonQueryAsyncTest WHERE Id = 3", TestContext.Current.CancellationToken);
            await dr.ReadAsync(TestContext.Current.CancellationToken);
            Assert.Equal("Val3Update", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task ExecuteNonQueryAsync4()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            using var trans = connection.BeginTransaction();
            var result = await db.ExecuteNonQueryAsync(trans, "UpdateNonQueryAsyncData", TestContext.Current.CancellationToken, 4, "Val4Update");
            Assert.Equal(1, result);
            using (var dr = await db.ExecuteReaderAsync(trans, CommandType.Text, "SELECT * FROM NonQueryAsyncTest WHERE Id = 4", TestContext.Current.CancellationToken))
            {
                await dr.ReadAsync(TestContext.Current.CancellationToken);
                Assert.Equal("Val4Update", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
            }
            trans.Rollback();
            using (var dr = await db.ExecuteReaderAsync(CommandType.Text, "SELECT * FROM NonQueryAsyncTest WHERE Id = 4", TestContext.Current.CancellationToken))
            {
                await dr.ReadAsync(TestContext.Current.CancellationToken);
                Assert.Equal("Val4", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
            }
        }

        [Fact]
        public async Task ExecuteNonQueryAsync5()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            var result = await db.ExecuteNonQueryAsync(CommandType.Text, "UPDATE NonQueryAsyncTest SET Value = 'Val5Update' WHERE Id = 5", TestContext.Current.CancellationToken);
            Assert.Equal(1, result);
            using var dr = await db.ExecuteReaderAsync(CommandType.Text, "SELECT * FROM NonQueryAsyncTest WHERE Id = 5", TestContext.Current.CancellationToken);
            await dr.ReadAsync(TestContext.Current.CancellationToken);
            Assert.Equal("Val5Update", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task ExecuteNonQueryAsync6()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            using var trans = connection.BeginTransaction();
            var result = await db.ExecuteNonQueryAsync(trans, CommandType.Text, "UPDATE NonQueryAsyncTest SET Value = 'Val6Update' WHERE Id = 6", TestContext.Current.CancellationToken);
            Assert.Equal(1, result);
            using (var dr = await db.ExecuteReaderAsync(trans, CommandType.Text, "SELECT * FROM NonQueryAsyncTest WHERE Id = 6", TestContext.Current.CancellationToken))
            {
                await dr.ReadAsync(TestContext.Current.CancellationToken);
                Assert.Equal("Val6Update", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
            }
            trans.Rollback();
            using (var dr = await db.ExecuteReaderAsync(CommandType.Text, "SELECT * FROM NonQueryAsyncTest WHERE Id = 6", TestContext.Current.CancellationToken))
            {
                await dr.ReadAsync(TestContext.Current.CancellationToken);
                Assert.Equal("Val6", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
            }
        }

        [Fact]
        public async Task ExecuteNonQueryAsync7()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            var result = await db.ExecuteNonQueryAsync("UpdateNonQueryAsyncData", 3, "Val3Update");
            Assert.Equal(1, result);
            using var dr = await db.ExecuteReaderAsync(CommandType.Text, "SELECT * FROM NonQueryAsyncTest WHERE Id = 3", TestContext.Current.CancellationToken);
            await dr.ReadAsync(TestContext.Current.CancellationToken);
            Assert.Equal("Val3Update", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task ExecuteNonQueryAsync8()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            using var trans = connection.BeginTransaction();
            var result = await db.ExecuteNonQueryAsync(trans, "UpdateNonQueryAsyncData", 4, "Val4Update");
            Assert.Equal(1, result);
            using (var dr = await db.ExecuteReaderAsync(trans, CommandType.Text, "SELECT * FROM NonQueryAsyncTest WHERE Id = 4", TestContext.Current.CancellationToken))
            {
                await dr.ReadAsync(TestContext.Current.CancellationToken);
                Assert.Equal("Val4Update", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
            }
            trans.Rollback();
            using (var dr = await db.ExecuteReaderAsync(CommandType.Text, "SELECT * FROM NonQueryAsyncTest WHERE Id = 4", TestContext.Current.CancellationToken))
            {
                await dr.ReadAsync(TestContext.Current.CancellationToken);
                Assert.Equal("Val4", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
            }
        }

        //

        [Fact]
        public async Task ExecuteReaderAsync1()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var command = new SqlCommand("SELECT * FROM TestTable ORDER BY Id");
            using var dr = await db.ExecuteReaderAsync(command, TestContext.Current.CancellationToken);
            int count = 0;
            while (await dr.ReadAsync(TestContext.Current.CancellationToken))
            {
                count++;
                Assert.Equal(count, Convert.ToInt32(await dr.GetFieldValueAsync<int>(dr.GetOrdinal("Id"), TestContext.Current.CancellationToken)));
                Assert.Equal($"Val{count}", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
            }
            Assert.Equal(3, count);
        }

        [Fact]
        public async Task ExecuteReaderAsync2()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            using var trans = connection.BeginTransaction();
            await db.ExecuteNonQueryAsync(trans, CommandType.Text, "DELETE FROM TestTable WHERE Id = 3", TestContext.Current.CancellationToken);
            using var command = new SqlCommand("SELECT * FROM TestTable ORDER BY Id");
            using var dr = await db.ExecuteReaderAsync(command, trans, TestContext.Current.CancellationToken);
            int count = 0;
            while (await dr.ReadAsync(TestContext.Current.CancellationToken))
            {
                count++;
                Assert.Equal(count, Convert.ToInt32(await dr.GetFieldValueAsync<int>(dr.GetOrdinal("Id"), TestContext.Current.CancellationToken)));
                Assert.Equal($"Val{count}", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
            }
            Assert.Equal(2, count);
        }

        [Fact]
        public async Task ExecuteReaderAsync3()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var dr = await db.ExecuteReaderAsync("GetTestTableData", TestContext.Current.CancellationToken, 1, 3);
            int count = 0;
            while (await dr.ReadAsync(TestContext.Current.CancellationToken))
            {
                count++;
                Assert.Equal(count, Convert.ToInt32(await dr.GetFieldValueAsync<int>(dr.GetOrdinal("Id"), TestContext.Current.CancellationToken)));
                Assert.Equal($"Val{count}", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
            }
            Assert.Equal(3, count);
        }

        [Fact]
        public async Task ExecuteReaderAsync4()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            using var trans = connection.BeginTransaction();
            await db.ExecuteNonQueryAsync(trans, CommandType.Text, "DELETE FROM TestTable WHERE Id = 3", TestContext.Current.CancellationToken);
            using var dr = await db.ExecuteReaderAsync(trans, "GetTestTableData", TestContext.Current.CancellationToken, 1, 3);
            int count = 0;
            while (await dr.ReadAsync(TestContext.Current.CancellationToken))
            {
                count++;
                Assert.Equal(count, Convert.ToInt32(await dr.GetFieldValueAsync<int>(dr.GetOrdinal("Id"), TestContext.Current.CancellationToken)));
                Assert.Equal($"Val{count}", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
            }
            Assert.Equal(2, count);
        }

        [Fact]
        public async Task ExecuteReaderAsync5()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var dr = await db.ExecuteReaderAsync(CommandType.Text, "SELECT * FROM TestTable ORDER BY Id", TestContext.Current.CancellationToken);
            int count = 0;
            while (await dr.ReadAsync(TestContext.Current.CancellationToken))
            {
                count++;
                Assert.Equal(count, Convert.ToInt32(await dr.GetFieldValueAsync<int>(dr.GetOrdinal("Id"), TestContext.Current.CancellationToken)));
                Assert.Equal($"Val{count}", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
            }
            Assert.Equal(3, count);
        }

        [Fact]
        public async Task ExecuteReaderAsync6()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            using var trans = connection.BeginTransaction();
            await db.ExecuteNonQueryAsync(trans, CommandType.Text, "DELETE FROM TestTable WHERE Id = 3", TestContext.Current.CancellationToken);
            using var dr = await db.ExecuteReaderAsync(trans, CommandType.Text, "SELECT * FROM TestTable ORDER BY Id", TestContext.Current.CancellationToken);
            int count = 0;
            while (await dr.ReadAsync(TestContext.Current.CancellationToken))
            {
                count++;
                Assert.Equal(count, Convert.ToInt32(await dr.GetFieldValueAsync<int>(dr.GetOrdinal("Id"), TestContext.Current.CancellationToken)));
                Assert.Equal($"Val{count}", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
            }
            Assert.Equal(2, count);
        }

        [Fact]
        public async Task ExecuteReaderAsync7()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var dr = await db.ExecuteReaderAsync("GetTestTableData", 1, 3);
            int count = 0;
            while (await dr.ReadAsync(TestContext.Current.CancellationToken))
            {
                count++;
                Assert.Equal(count, Convert.ToInt32(await dr.GetFieldValueAsync<int>(dr.GetOrdinal("Id"), TestContext.Current.CancellationToken)));
                Assert.Equal($"Val{count}", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
            }
            Assert.Equal(3, count);
        }

        [Fact]
        public async Task ExecuteReaderAsync8()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            using var trans = connection.BeginTransaction();
            await db.ExecuteNonQueryAsync(trans, CommandType.Text, "DELETE FROM TestTable WHERE Id = 3", TestContext.Current.CancellationToken);
            using var dr = await db.ExecuteReaderAsync(trans, "GetTestTableData", 1, 3);
            int count = 0;
            while (await dr.ReadAsync(TestContext.Current.CancellationToken))
            {
                count++;
                Assert.Equal(count, Convert.ToInt32(await dr.GetFieldValueAsync<int>(dr.GetOrdinal("Id"), TestContext.Current.CancellationToken)));
                Assert.Equal($"Val{count}", await dr.GetFieldValueAsync<string>(dr.GetOrdinal("Value"), TestContext.Current.CancellationToken));
            }
            Assert.Equal(2, count);
        }

        //

        [Fact]
        public async Task ExecuteScalarAsync1()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var command = new SqlCommand("SELECT Value FROM TestTable WHERE Id = @Id");
            db.AddInParameter(command, "@Id", DbType.Int32, 1);
            var result = await db.ExecuteScalarAsync(command, TestContext.Current.CancellationToken);
            Assert.Equal("Val1", result);
        }

        [Fact]
        public async Task ExecuteScalarAsync2()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            using var trans = connection.BeginTransaction();
            await db.ExecuteNonQueryAsync(trans, CommandType.Text, "INSERT INTO TestTable (Id, Value) VALUES (4, 'Val4')", TestContext.Current.CancellationToken);
            using var command = new SqlCommand("SELECT Value FROM TestTable WHERE Id = @Id");
            db.AddInParameter(command, "@Id", DbType.Int32, 4);
            var result = await db.ExecuteScalarAsync(command, trans, TestContext.Current.CancellationToken);
            trans.Rollback();
            Assert.Equal("Val4", result);
        }

        [Fact]
        public async Task ExecuteScalarAsync3()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            var result = await db.ExecuteScalarAsync("GetTestData", TestContext.Current.CancellationToken, 2);
            Assert.Equal("Val2", result);
        }

        [Fact]
        public async Task ExecuteScalarAsync4()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            using var trans = connection.BeginTransaction();
            await db.ExecuteNonQueryAsync(trans, CommandType.Text, "INSERT INTO TestTable (Id, Value) VALUES (4, 'Val4')", TestContext.Current.CancellationToken);
            var result = await db.ExecuteScalarAsync(trans, "GetTestData", TestContext.Current.CancellationToken, 4);
            trans.Rollback();
            Assert.Equal("Val4", result);
        }

        [Fact]
        public async Task ExecuteScalarAsync5()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            var result = await db.ExecuteScalarAsync(CommandType.Text, "SELECT Value FROM TestTable WHERE Id = 2", TestContext.Current.CancellationToken);
            Assert.Equal("Val2", result);
        }

        [Fact]
        public async Task ExecuteScalarAsync6()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            using var trans = connection.BeginTransaction();
            await db.ExecuteNonQueryAsync(trans, CommandType.Text, "INSERT INTO TestTable (Id, Value) VALUES (4, 'Val4')", TestContext.Current.CancellationToken);
            var result = await db.ExecuteScalarAsync(trans, CommandType.Text, "SELECT Value FROM TestTable WHERE Id = 4", TestContext.Current.CancellationToken);
            trans.Rollback();
            Assert.Equal("Val4", result);
        }

        [Fact]
        public async Task ExecuteScalarAsync7()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            var result = await db.ExecuteScalarAsync("GetTestData", 2);
            Assert.Equal("Val2", result);
        }

        [Fact]
        public async Task ExecuteScalarAsync8()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            using var trans = connection.BeginTransaction();
            await db.ExecuteNonQueryAsync(trans, CommandType.Text, "INSERT INTO TestTable (Id, Value) VALUES (4, 'Val4')", TestContext.Current.CancellationToken);
            var result = await db.ExecuteScalarAsync(trans, "GetTestData", 4);
            trans.Rollback();
            Assert.Equal("Val4", result);
        }

        //

        [Fact]
        public async Task ExecuteNonQueryAsyncException()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            DbCommand nullCommand = null!;
            DbTransaction nullTrans = null!;
            string nullText = null!;
            using var connection = new SqlConnection(ConnectionString);
            connection.Open();
            using var trans = connection.BeginTransaction();
            using var command = new SqlCommand();
            // 1
            await Assert.ThrowsAsync<ArgumentNullException>("command", async () => await db.ExecuteNonQueryAsync(nullCommand, TestContext.Current.CancellationToken));
            // 2
            await Assert.ThrowsAsync<ArgumentNullException>("command", async () => await db.ExecuteNonQueryAsync(nullCommand, nullTrans, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>("transaction", async () => await db.ExecuteNonQueryAsync(command, nullTrans, TestContext.Current.CancellationToken));
            // 3
            await Assert.ThrowsAsync<ArgumentNullException>("storedProcedureName", async () => await db.ExecuteNonQueryAsync(nullText, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>("storedProcedureName", async () => await db.ExecuteNonQueryAsync("", TestContext.Current.CancellationToken));
            // 4
            await Assert.ThrowsAsync<ArgumentNullException>("storedProcedureName", async () => await db.ExecuteNonQueryAsync(nullTrans, nullText, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>("storedProcedureName", async () => await db.ExecuteNonQueryAsync(nullTrans, "", TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>("transaction", async () => await db.ExecuteNonQueryAsync(nullTrans, "GetTestTableData", TestContext.Current.CancellationToken, 1, 2));
            // 5
            await Assert.ThrowsAsync<ArgumentNullException>("commandText", async () => await db.ExecuteNonQueryAsync(CommandType.Text, nullText, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>("commandText", async () => await db.ExecuteNonQueryAsync(CommandType.Text, "", TestContext.Current.CancellationToken));
            // 6
            await Assert.ThrowsAsync<ArgumentNullException>("commandText", async () => await db.ExecuteNonQueryAsync(nullTrans, CommandType.Text, nullText, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>("commandText", async () => await db.ExecuteNonQueryAsync(nullTrans, CommandType.Text, "", TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>("transaction", async () => await db.ExecuteNonQueryAsync(nullTrans, CommandType.Text, "SELECT 1", TestContext.Current.CancellationToken));
            // 7
            await Assert.ThrowsAsync<ArgumentNullException>("storedProcedureName", async () => await db.ExecuteNonQueryAsync(nullText));
            await Assert.ThrowsAsync<ArgumentException>("storedProcedureName", async () => await db.ExecuteNonQueryAsync(""));
            // 8
            await Assert.ThrowsAsync<ArgumentNullException>("storedProcedureName", async () => await db.ExecuteNonQueryAsync(nullTrans, nullText));
            await Assert.ThrowsAsync<ArgumentException>("storedProcedureName", async () => await db.ExecuteNonQueryAsync(nullTrans, ""));
            await Assert.ThrowsAsync<ArgumentNullException>("transaction", async () => await db.ExecuteNonQueryAsync(nullTrans, "GetTestTableData", 1, 2));
        }

        [Fact]
        public async Task TransactionOverloadsReturnArgumentExceptionInTask()
        {
            // 他の非同期メソッドと同じく、引数の例外も呼び出し時ではなく Task から発生する。
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            DbCommand nullCommand = null!;
            DbTransaction nullTrans = null!;
            using var command = new SqlCommand();

            var nonQueryTask = db.ExecuteNonQueryAsync(nullCommand, nullTrans, TestContext.Current.CancellationToken);
            await Assert.ThrowsAsync<ArgumentNullException>("command", () => nonQueryTask);
            nonQueryTask = db.ExecuteNonQueryAsync(command, nullTrans, TestContext.Current.CancellationToken);
            await Assert.ThrowsAsync<ArgumentNullException>("transaction", () => nonQueryTask);

            var readerTask = db.ExecuteReaderAsync(nullCommand, nullTrans, TestContext.Current.CancellationToken);
            await Assert.ThrowsAsync<ArgumentNullException>("command", () => readerTask);
            readerTask = db.ExecuteReaderAsync(command, nullTrans, TestContext.Current.CancellationToken);
            await Assert.ThrowsAsync<ArgumentNullException>("transaction", () => readerTask);

            var scalarTask = db.ExecuteScalarAsync(nullCommand, nullTrans, TestContext.Current.CancellationToken);
            await Assert.ThrowsAsync<ArgumentNullException>("command", () => scalarTask);
            scalarTask = db.ExecuteScalarAsync(command, nullTrans, TestContext.Current.CancellationToken);
            await Assert.ThrowsAsync<ArgumentNullException>("transaction", () => scalarTask);
        }

        [Fact]
        public async Task ExecuteNonQueryAsyncOutputParameter()
        {
            // 出力パラメーターと戻り値は、非同期の実行が完了した後に取得できる。
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var command = db.GetStoredProcCommand("GetTestDataOutput", 2, null);
            await db.ExecuteNonQueryAsync(command, TestContext.Current.CancellationToken);
            Assert.Equal("Val2", db.GetParameterValue(command, "@Value"));
            Assert.Equal(20, db.GetParameterValue(command, "@RETURN_VALUE"));
        }

        // 接続を自分で開くオーバーロードは、実行後（Reader は破棄後）に接続を閉じる。
        // トランザクションを受け取るオーバーロードは、呼び出し元の接続を閉じない。

        [Fact]
        public async Task ExecuteNonQueryAsyncClosesConnection()
        {
            var ct = TestContext.Current.CancellationToken;
            using var command = new SqlCommand("SELECT 1");
            // 1
            await AssertClosesConnectionAsync(db => db.ExecuteNonQueryAsync(command, ct));
            // 3
            await AssertClosesConnectionAsync(db => db.ExecuteNonQueryAsync("GetTestData", ct, 1));
            // 5
            await AssertClosesConnectionAsync(db => db.ExecuteNonQueryAsync(CommandType.Text, "SELECT 1", ct));
            // 7
            await AssertClosesConnectionAsync(db => db.ExecuteNonQueryAsync("GetTestData", 1));
        }

        [Fact]
        public async Task ExecuteScalarAsyncClosesConnection()
        {
            var ct = TestContext.Current.CancellationToken;
            using var command = new SqlCommand("SELECT 1");
            // 1
            await AssertClosesConnectionAsync(db => db.ExecuteScalarAsync(command, ct));
            // 3
            await AssertClosesConnectionAsync(db => db.ExecuteScalarAsync("GetTestData", ct, 1));
            // 5
            await AssertClosesConnectionAsync(db => db.ExecuteScalarAsync(CommandType.Text, "SELECT 1", ct));
            // 7
            await AssertClosesConnectionAsync(db => db.ExecuteScalarAsync("GetTestData", 1));
        }

        [Fact]
        public async Task ExecuteReaderAsyncClosesConnectionOnDispose()
        {
            var ct = TestContext.Current.CancellationToken;
            using var command = new SqlCommand("SELECT 1");
            // 1
            await AssertReaderClosesConnectionAsync(db => db.ExecuteReaderAsync(command, ct));
            // 3
            await AssertReaderClosesConnectionAsync(db => db.ExecuteReaderAsync("GetTestData", ct, 1));
            // 5
            await AssertReaderClosesConnectionAsync(db => db.ExecuteReaderAsync(CommandType.Text, "SELECT 1", ct));
            // 7
            await AssertReaderClosesConnectionAsync(db => db.ExecuteReaderAsync("GetTestData", 1));
        }

        [Fact]
        public async Task ExecuteReaderAsyncWithTransactionKeepsConnectionOpen()
        {
            var ct = TestContext.Current.CancellationToken;
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(ct);
            using var trans = connection.BeginTransaction();
            using var command = new SqlCommand("SELECT 1");
            // 2
            (await db.ExecuteReaderAsync(command, trans, ct)).Dispose();
            Assert.Equal(ConnectionState.Open, connection.State);
            // 4
            (await db.ExecuteReaderAsync(trans, "GetTestData", ct, 1)).Dispose();
            Assert.Equal(ConnectionState.Open, connection.State);
            // 6
            (await db.ExecuteReaderAsync(trans, CommandType.Text, "SELECT 1", ct)).Dispose();
            Assert.Equal(ConnectionState.Open, connection.State);
            // 8
            (await db.ExecuteReaderAsync(trans, "GetTestData", 1)).Dispose();
            Assert.Equal(ConnectionState.Open, connection.State);
        }

        // 新しい Database で実行し、実行に使った接続（最後に作られた接続）が閉じられていることを確認する。
        private async Task AssertClosesConnectionAsync(Func<Database, Task> executeAsync)
        {
            var factory = new ConnectionRecordingFactory();
            await executeAsync(new Database(ConnectionString, factory));
            Assert.Equal(ConnectionState.Closed, factory.LastConnection!.State);
        }

        // Reader を読める間は接続が開いており、Reader を破棄すると接続が閉じられることを確認する。
        private async Task AssertReaderClosesConnectionAsync(Func<Database, Task<DbDataReader>> executeReaderAsync)
        {
            var factory = new ConnectionRecordingFactory();
            var reader = await executeReaderAsync(new Database(ConnectionString, factory));
            var connection = factory.LastConnection!;
            Assert.Equal(ConnectionState.Open, connection.State);
            reader.Dispose();
            Assert.Equal(ConnectionState.Closed, connection.State);
        }

        [Fact]
        public async Task ExecuteReaderAsyncClosesConnectionOnError()
        {
            var factory = new ConnectionRecordingFactory();
            var db = new Database(ConnectionString, factory);
            using var otherConnection = new SqlConnection(ConnectionString);
            await otherConnection.OpenAsync(TestContext.Current.CancellationToken);
            using var otherTrans = otherConnection.BeginTransaction();
            // A transaction of another connection is rejected before the data reader is created.
            using var command = new SqlCommand("SELECT 1") { Transaction = otherTrans };
            await Assert.ThrowsAsync<InvalidOperationException>(async () => await db.ExecuteReaderAsync(command, TestContext.Current.CancellationToken));
            Assert.Equal(1, factory.CreatedConnectionCount);
            Assert.Equal(ConnectionState.Closed, factory.LastConnection!.State);
        }

        [Fact]
        public async Task ExecuteReaderAsyncException()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            DbCommand nullCommand = null!;
            DbTransaction nullTrans = null!;
            string nullText = null!;
            using var connection = new SqlConnection(ConnectionString);
            connection.Open();
            using var trans = connection.BeginTransaction();
            using var command = new SqlCommand();
            // 1
            await Assert.ThrowsAsync<ArgumentNullException>("command", async () => await db.ExecuteReaderAsync(nullCommand, TestContext.Current.CancellationToken));
            // 2
            await Assert.ThrowsAsync<ArgumentNullException>("command", async () => await db.ExecuteReaderAsync(nullCommand, nullTrans, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>("transaction", async () => await db.ExecuteReaderAsync(command, nullTrans, TestContext.Current.CancellationToken));
            // 3
            await Assert.ThrowsAsync<ArgumentNullException>("storedProcedureName", async () => await db.ExecuteReaderAsync(nullText, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>("storedProcedureName", async () => await db.ExecuteReaderAsync("", TestContext.Current.CancellationToken));
            // 4
            await Assert.ThrowsAsync<ArgumentNullException>("storedProcedureName", async () => await db.ExecuteReaderAsync(nullTrans, nullText, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>("storedProcedureName", async () => await db.ExecuteReaderAsync(nullTrans, "", TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>("transaction", async () => await db.ExecuteReaderAsync(nullTrans, "GetTestTableData", TestContext.Current.CancellationToken, 1, 2));
            // 5
            await Assert.ThrowsAsync<ArgumentNullException>("commandText", async () => await db.ExecuteReaderAsync(CommandType.Text, nullText, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>("commandText", async () => await db.ExecuteReaderAsync(CommandType.Text, "", TestContext.Current.CancellationToken));
            // 6
            await Assert.ThrowsAsync<ArgumentNullException>("commandText", async () => await db.ExecuteReaderAsync(nullTrans, CommandType.Text, nullText, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>("commandText", async () => await db.ExecuteReaderAsync(nullTrans, CommandType.Text, "", TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>("transaction", async () => await db.ExecuteReaderAsync(nullTrans, CommandType.Text, "SELECT 1", TestContext.Current.CancellationToken));
            // 7
            await Assert.ThrowsAsync<ArgumentNullException>("storedProcedureName", async () => await db.ExecuteReaderAsync(nullText));
            await Assert.ThrowsAsync<ArgumentException>("storedProcedureName", async () => await db.ExecuteReaderAsync(""));
            // 8
            await Assert.ThrowsAsync<ArgumentNullException>("storedProcedureName", async () => await db.ExecuteReaderAsync(nullTrans, nullText));
            await Assert.ThrowsAsync<ArgumentException>("storedProcedureName", async () => await db.ExecuteReaderAsync(nullTrans, ""));
            await Assert.ThrowsAsync<ArgumentNullException>("transaction", async () => await db.ExecuteReaderAsync(nullTrans, "GetTestTableData", 1, 2));
        }

        [Fact]
        public async Task ExecuteScalarAsyncException()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            DbCommand nullCommand = null!;
            DbTransaction nullTrans = null!;
            string nullText = null!;
            using var connection = new SqlConnection(ConnectionString);
            connection.Open();
            using var trans = connection.BeginTransaction();
            using var command = new SqlCommand();
            // 1
            await Assert.ThrowsAsync<ArgumentNullException>("command", async () => await db.ExecuteScalarAsync(nullCommand, TestContext.Current.CancellationToken));
            // 2
            await Assert.ThrowsAsync<ArgumentNullException>("command", async () => await db.ExecuteScalarAsync(nullCommand, nullTrans, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>("transaction", async () => await db.ExecuteScalarAsync(command, nullTrans, TestContext.Current.CancellationToken));
            // 3
            await Assert.ThrowsAsync<ArgumentNullException>("storedProcedureName", async () => await db.ExecuteScalarAsync(nullText, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>("storedProcedureName", async () => await db.ExecuteScalarAsync("", TestContext.Current.CancellationToken));
            // 4
            await Assert.ThrowsAsync<ArgumentNullException>("storedProcedureName", async () => await db.ExecuteScalarAsync(nullTrans, nullText, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>("storedProcedureName", async () => await db.ExecuteScalarAsync(nullTrans, "", TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>("transaction", async () => await db.ExecuteScalarAsync(nullTrans, "GetTestTableData", TestContext.Current.CancellationToken, 1, 2));
            // 5
            await Assert.ThrowsAsync<ArgumentNullException>("commandText", async () => await db.ExecuteScalarAsync(CommandType.Text, nullText, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>("commandText", async () => await db.ExecuteScalarAsync(CommandType.Text, "", TestContext.Current.CancellationToken));
            // 6
            await Assert.ThrowsAsync<ArgumentNullException>("commandText", async () => await db.ExecuteScalarAsync(nullTrans, CommandType.Text, nullText, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>("commandText", async () => await db.ExecuteScalarAsync(nullTrans, CommandType.Text, "", TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>("transaction", async () => await db.ExecuteScalarAsync(nullTrans, CommandType.Text, "SELECT 1", TestContext.Current.CancellationToken));
            // 7
            await Assert.ThrowsAsync<ArgumentNullException>("storedProcedureName", async () => await db.ExecuteScalarAsync(nullText));
            await Assert.ThrowsAsync<ArgumentException>("storedProcedureName", async () => await db.ExecuteScalarAsync(""));
            // 8
            await Assert.ThrowsAsync<ArgumentNullException>("storedProcedureName", async () => await db.ExecuteScalarAsync(nullTrans, nullText));
            await Assert.ThrowsAsync<ArgumentException>("storedProcedureName", async () => await db.ExecuteScalarAsync(nullTrans, ""));
            await Assert.ThrowsAsync<ArgumentNullException>("transaction", async () => await db.ExecuteScalarAsync(nullTrans, "GetTestTableData", 1, 2));
        }

        //

        // キャンセル済みのトークンを渡し、各オーバーロードがトークンを受け渡していることを確認する。
        // トランザクションを使わないオーバーロードは接続を開く時点で、使うオーバーロードは実行する時点でキャンセルされる。

        [Fact]
        public async Task ExecuteNonQueryAsyncCanceled()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            using var trans = connection.BeginTransaction();
            using var command = new SqlCommand("SELECT 1");
            var canceled = new CancellationToken(true);
            // 1
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteNonQueryAsync(command, canceled));
            // 2
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteNonQueryAsync(command, trans, canceled));
            // 3
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteNonQueryAsync("GetTestData", canceled, 1));
            // 4
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteNonQueryAsync(trans, "GetTestData", canceled, 1));
            // 5
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteNonQueryAsync(CommandType.Text, "SELECT 1", canceled));
            // 6
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteNonQueryAsync(trans, CommandType.Text, "SELECT 1", canceled));
        }

        [Fact]
        public async Task ExecuteReaderAsyncCanceled()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            using var trans = connection.BeginTransaction();
            using var command = new SqlCommand("SELECT 1");
            var canceled = new CancellationToken(true);
            // 1
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteReaderAsync(command, canceled));
            // 2
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteReaderAsync(command, trans, canceled));
            // 3
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteReaderAsync("GetTestData", canceled, 1));
            // 4
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteReaderAsync(trans, "GetTestData", canceled, 1));
            // 5
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteReaderAsync(CommandType.Text, "SELECT 1", canceled));
            // 6
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteReaderAsync(trans, CommandType.Text, "SELECT 1", canceled));
        }

        [Fact]
        public async Task ExecuteScalarAsyncCanceled()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            using var trans = connection.BeginTransaction();
            using var command = new SqlCommand("SELECT 1");
            var canceled = new CancellationToken(true);
            // 1
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteScalarAsync(command, canceled));
            // 2
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteScalarAsync(command, trans, canceled));
            // 3
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteScalarAsync("GetTestData", canceled, 1));
            // 4
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteScalarAsync(trans, "GetTestData", canceled, 1));
            // 5
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteScalarAsync(CommandType.Text, "SELECT 1", canceled));
            // 6
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.ExecuteScalarAsync(trans, CommandType.Text, "SELECT 1", canceled));
        }

        // 接続を開いた後にキャンセルされ（通常は SQL の実行中）、接続が閉じられることを確認する。
        // トークンが実行に渡っていなければ、WAITFOR の 10 秒を待ってから正常に終わるためテストが失敗する。
        // WAITFOR はコマンドの既定のタイムアウト（30 秒）より短くし、タイムアウトの SqlException と区別する。

        [Fact]
        public async Task ExecuteNonQueryAsyncCanceledAfterOpen()
        {
            using var cts = new CancellationTokenSource();
            var stopwatch = new Stopwatch();
            var factory = CreateCancelAfterOpenFactory(cts, stopwatch);
            var db = new Database(ConnectionString, factory);
            var ex = await Record.ExceptionAsync(() => db.ExecuteNonQueryAsync(CommandType.Text, "WAITFOR DELAY '00:00:10'", cts.Token));
            AssertCanceledAfterOpen(ex, cts, stopwatch, factory);
        }

        [Fact]
        public async Task ExecuteReaderAsyncCanceledAfterOpen()
        {
            using var cts = new CancellationTokenSource();
            var stopwatch = new Stopwatch();
            var factory = CreateCancelAfterOpenFactory(cts, stopwatch);
            var db = new Database(ConnectionString, factory);
            var ex = await Record.ExceptionAsync(() => db.ExecuteReaderAsync(CommandType.Text, "WAITFOR DELAY '00:00:10'; SELECT 1", cts.Token));
            AssertCanceledAfterOpen(ex, cts, stopwatch, factory);
        }

        [Fact]
        public async Task ExecuteScalarAsyncCanceledAfterOpen()
        {
            using var cts = new CancellationTokenSource();
            var stopwatch = new Stopwatch();
            var factory = CreateCancelAfterOpenFactory(cts, stopwatch);
            var db = new Database(ConnectionString, factory);
            var ex = await Record.ExceptionAsync(() => db.ExecuteScalarAsync(CommandType.Text, "WAITFOR DELAY '00:00:10'; SELECT 1", cts.Token));
            AssertCanceledAfterOpen(ex, cts, stopwatch, factory);
        }

        // 接続を開くのに時間がかかっても影響を受けないように、接続が開いてからキャンセルを予約し、時間を計り始める。
        private static ConnectionRecordingFactory CreateCancelAfterOpenFactory(CancellationTokenSource cts, Stopwatch stopwatch)
            => new()
            {
                ConnectionCreated = connection => connection.StateChange += (_, e) =>
                {
                    if (e.CurrentState == ConnectionState.Open)
                    {
                        stopwatch.Start();
                        cts.CancelAfter(TimeSpan.FromMilliseconds(500));
                    }
                },
            };

        // SqlClient は実行中のキャンセルを SqlException（重大なエラー）として報告する。
        // 実行を始める前にキャンセルが間に合った場合は OperationCanceledException になるため、
        // どちらも接続を開いた後のキャンセルとして許容する。
        // ほかのエラーやタイムアウトと区別するため、キャンセルされたことと、WAITFOR より十分早く中断されたことも確認する。
        private static void AssertCanceledAfterOpen(Exception? ex, CancellationTokenSource cts, Stopwatch stopwatch, ConnectionRecordingFactory factory)
        {
            Assert.True(ex is SqlException or OperationCanceledException, $"Unexpected exception: {ex?.ToString() ?? "(none)"}");
            Assert.True(cts.IsCancellationRequested);
            Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(5), $"The command was not interrupted early: {stopwatch.Elapsed}");
            Assert.Equal(ConnectionState.Closed, factory.LastConnection!.State);
        }
    }
}
