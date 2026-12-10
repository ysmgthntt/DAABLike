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
        private void PrepareUpdateTest(string tableName, out SqlCommand insertCommand, out SqlCommand updateCommand, out SqlCommand deleteCommand)
        {
            using var connection = new SqlConnection(ConnectionString);
            connection.Open();

            using var command = new SqlCommand("", connection);
            command.CommandText = $"DROP TABLE IF EXISTS {tableName}";
            command.ExecuteNonQuery();
            command.CommandText = $"CREATE TABLE {tableName} (Id INT PRIMARY KEY, Value NVARCHAR(10))";
            command.ExecuteNonQuery();
            for (int i = 1; i <= 3; i++)
            {
                command.CommandText = $"INSERT INTO {tableName} (Id, Value) VALUES ({i}, 'Val{i}')";
                command.ExecuteNonQuery();
            }

            insertCommand = new SqlCommand($"INSERT INTO {tableName} (Id, Value) VALUES (@Id, @Value)");
            insertCommand.Parameters.Add("@Id", SqlDbType.Int, 0, "Id");
            insertCommand.Parameters.Add("@Value", SqlDbType.NVarChar, 0, "Value");

            updateCommand = new SqlCommand($"UPDATE {tableName} SET Id = @Id, Value = @Value WHERE Id = @Old_Id");
            updateCommand.Parameters.Add("@Id", SqlDbType.Int, 0, "Id");
            updateCommand.Parameters.Add("@Value", SqlDbType.NVarChar, 0, "Value");
            updateCommand.Parameters.Add("@Old_Id", SqlDbType.Int, 0, "Id")
                .SourceVersion = DataRowVersion.Original;

            deleteCommand = new SqlCommand($"DELETE {tableName} WHERE Id = @Old_Id");
            deleteCommand.Parameters.Add("@Old_Id", SqlDbType.Int, 0, "Id")
                .SourceVersion = DataRowVersion.Original;
        }

        private static void AssertRowSucceeded(DataRow row)
        {
            Assert.False(row.HasErrors);
            Assert.Empty(row.RowError);
            Assert.Equal(DataRowState.Unchanged, row.RowState);
        }

        // 失敗した行は変更が確定されず、元の RowState のまま残る。
        private static void AssertRowFailed(DataRow row, DataRowState expectedState = DataRowState.Modified)
        {
            Assert.True(row.HasErrors);
            Assert.NotEmpty(row.RowError);
            Assert.Equal(expectedState, row.RowState);
        }

        // Theory はテストランナーによって件数の数え方が異なるため、Fact の中で batchSize ごとに繰り返す。
        // 失敗したときに、どの batchSize で失敗したかを例外のメッセージに残す。
        private static void RunForEachBatchSize(Action<int> test)
        {
            foreach (int batchSize in new[] { 0, 1, 2, 10, 50, 100 })
            {
                try
                {
                    test(batchSize);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException($"Failed with batchSize = {batchSize}.", ex);
                }
            }
        }

        // テスト名の番号は、確認するオーバーロードを表す（Database.cs に書かれている順とは異なる）。
        // 番号の後の Standard / Transactional / Continue は、渡す UpdateBehavior を表す。
        //   1: (..., updateBehavior)
        //   2: (..., updateBehavior, updateBatchSize)
        //   3: (..., transaction)
        //   4: (..., transaction, updateBatchSize)

        [Fact]
        public void UpdateDataSet1Standard()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            string tableName = "UpdateTest1Standard";
            PrepareUpdateTest(tableName, out var insertCommand, out var updateCommand, out var deleteCommand);
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                var dt = ds.Tables[0];

                dt.Rows[1]["Value"] = "Val2Update";
                dt.Rows[2].Delete();

                var newrow = dt.NewRow();
                newrow["Id"] = 4;
                newrow["Value"] = "Val4";
                dt.Rows.Add(newrow);

                db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, UpdateBehavior.Standard);
            }
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                var dt = ds.Tables[0];

                Assert.Equal(3, dt.Rows.Count);

                Assert.Equal("Val2Update", dt.Rows[1]["Value"]);
                Assert.Equal(4, dt.Rows[2]["Id"]);
                Assert.Equal("Val4", dt.Rows[2]["Value"]);

                dt.Rows[0]["Value"] = "1234567890";
                dt.Rows[1]["Value"] = "12345678901";
                dt.Rows[2]["Value"] = "1234567890";
                Assert.Throws<SqlException>(() => db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, UpdateBehavior.Standard));
            }
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                var dt = ds.Tables[0];

                Assert.Equal("1234567890", dt.Rows[0]["Value"]);
                Assert.Equal("Val2Update", dt.Rows[1]["Value"]);
                Assert.Equal("Val4", dt.Rows[2]["Value"]);
            }
        }

        [Fact]
        public void UpdateDataSet1Transactional()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            string tableName = "UpdateTest1Transactional";
            PrepareUpdateTest(tableName, out var insertCommand, out var updateCommand, out var deleteCommand);
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                var dt = ds.Tables[0];

                dt.Rows[1]["Value"] = "Val2Update";
                dt.Rows[2].Delete();

                var newrow = dt.NewRow();
                newrow["Id"] = 4;
                newrow["Value"] = "Val4";
                dt.Rows.Add(newrow);

                db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, UpdateBehavior.Transactional);
            }
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                var dt = ds.Tables[0];

                Assert.Equal(3, dt.Rows.Count);

                Assert.Equal("Val2Update", dt.Rows[1]["Value"]);
                Assert.Equal(4, dt.Rows[2]["Id"]);
                Assert.Equal("Val4", dt.Rows[2]["Value"]);

                dt.Rows[0]["Value"] = "1234567890";
                dt.Rows[1]["Value"] = "12345678901";
                dt.Rows[2]["Value"] = "1234567890";
                Assert.Throws<SqlException>(() => db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, UpdateBehavior.Transactional));
            }
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                var dt = ds.Tables[0];

                Assert.Equal("Val1", dt.Rows[0]["Value"]);
                Assert.Equal("Val2Update", dt.Rows[1]["Value"]);
                Assert.Equal("Val4", dt.Rows[2]["Value"]);
            }
        }

        [Fact]
        public void UpdateDataSet1Continue()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            string tableName = "UpdateTest1Continue";
            PrepareUpdateTest(tableName, out var insertCommand, out var updateCommand, out var deleteCommand);
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                var dt = ds.Tables[0];

                dt.Rows[1]["Value"] = "Val2Update";
                dt.Rows[2].Delete();

                var newrow = dt.NewRow();
                newrow["Id"] = 4;
                newrow["Value"] = "Val4";
                dt.Rows.Add(newrow);

                db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, UpdateBehavior.Continue);
            }
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                var dt = ds.Tables[0];

                Assert.Equal(3, dt.Rows.Count);

                Assert.Equal("Val2Update", dt.Rows[1]["Value"]);
                Assert.Equal(4, dt.Rows[2]["Id"]);
                Assert.Equal("Val4", dt.Rows[2]["Value"]);

                dt.Rows[0]["Value"] = "1234567890";
                dt.Rows[1]["Value"] = "12345678901";
                dt.Rows[2]["Value"] = "1234567890";
                int rowsAffected = db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, UpdateBehavior.Continue);

                Assert.Equal(2, rowsAffected);
                AssertRowSucceeded(dt.Rows[0]);
                AssertRowFailed(dt.Rows[1]);
                AssertRowSucceeded(dt.Rows[2]);
            }
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                var dt = ds.Tables[0];

                Assert.Equal("1234567890", dt.Rows[0]["Value"]);
                Assert.Equal("Val2Update", dt.Rows[1]["Value"]);
                Assert.Equal("1234567890", dt.Rows[2]["Value"]);
            }
        }

        [Fact]
        public void UpdateDataSet2Standard()
            => RunForEachBatchSize(batchSize =>
            {
                var db = new Database(ConnectionString, SqlClientFactory.Instance);
                string tableName = "UpdateTest2Standard";
                PrepareUpdateTest(tableName, out var insertCommand, out var updateCommand, out var deleteCommand);
                using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
                {
                    var dt = ds.Tables[0];

                    dt.Rows[1]["Value"] = "Val2Update";
                    dt.Rows[2].Delete();

                    var newrow = dt.NewRow();
                    newrow["Id"] = 4;
                    newrow["Value"] = "Val4";
                    dt.Rows.Add(newrow);

                    db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, UpdateBehavior.Standard, batchSize);
                }
                using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
                {
                    var dt = ds.Tables[0];

                    Assert.Equal(3, dt.Rows.Count);

                    Assert.Equal("Val2Update", dt.Rows[1]["Value"]);
                    Assert.Equal(4, dt.Rows[2]["Id"]);
                    Assert.Equal("Val4", dt.Rows[2]["Value"]);

                    dt.Rows[0]["Value"] = "1234567890";
                    dt.Rows[1]["Value"] = "12345678901";
                    dt.Rows[2]["Value"] = "1234567890";
                    Assert.Throws<SqlException>(() => db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, UpdateBehavior.Standard, batchSize));
                }
                using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
                {
                    var dt = ds.Tables[0];

                    //Assert.Equal("1234567890", dt.Rows[0]["Value"]);
                    Assert.Equal("Val2Update", dt.Rows[1]["Value"]);
                    //Assert.Equal("Val4", dt.Rows[2]["Value"]);
                }
            });

        [Fact]
        public void UpdateDataSet2Transactional()
            => RunForEachBatchSize(batchSize =>
            {
                var db = new Database(ConnectionString, SqlClientFactory.Instance);
                string tableName = "UpdateTest2Transactional";
                PrepareUpdateTest(tableName, out var insertCommand, out var updateCommand, out var deleteCommand);
                using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
                {
                    var dt = ds.Tables[0];

                    dt.Rows[1]["Value"] = "Val2Update";
                    dt.Rows[2].Delete();

                    var newrow = dt.NewRow();
                    newrow["Id"] = 4;
                    newrow["Value"] = "Val4";
                    dt.Rows.Add(newrow);

                    db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, UpdateBehavior.Transactional, batchSize);
                }
                using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
                {
                    var dt = ds.Tables[0];

                    Assert.Equal(3, dt.Rows.Count);

                    Assert.Equal("Val2Update", dt.Rows[1]["Value"]);
                    Assert.Equal(4, dt.Rows[2]["Id"]);
                    Assert.Equal("Val4", dt.Rows[2]["Value"]);

                    dt.Rows[0]["Value"] = "1234567890";
                    dt.Rows[1]["Value"] = "12345678901";
                    dt.Rows[2]["Value"] = "1234567890";
                    Assert.Throws<SqlException>(() => db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, UpdateBehavior.Transactional, batchSize));
                }
                using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
                {
                    var dt = ds.Tables[0];

                    Assert.Equal("Val1", dt.Rows[0]["Value"]);
                    Assert.Equal("Val2Update", dt.Rows[1]["Value"]);
                    Assert.Equal("Val4", dt.Rows[2]["Value"]);
                }
            });

        [Fact]
        public void UpdateDataSet2Continue()
            => RunForEachBatchSize(batchSize =>
            {
                var db = new Database(ConnectionString, SqlClientFactory.Instance);
                string tableName = "UpdateTest2Continue";
                PrepareUpdateTest(tableName, out var insertCommand, out var updateCommand, out var deleteCommand);
                using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
                {
                    var dt = ds.Tables[0];

                    dt.Rows[1]["Value"] = "Val2Update";
                    dt.Rows[2].Delete();

                    var newrow = dt.NewRow();
                    newrow["Id"] = 4;
                    newrow["Value"] = "Val4";
                    dt.Rows.Add(newrow);

                    db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, UpdateBehavior.Continue, batchSize);
                }
                using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
                {
                    var dt = ds.Tables[0];

                    Assert.Equal(3, dt.Rows.Count);

                    Assert.Equal("Val2Update", dt.Rows[1]["Value"]);
                    Assert.Equal(4, dt.Rows[2]["Id"]);
                    Assert.Equal("Val4", dt.Rows[2]["Value"]);

                    dt.Rows[0]["Value"] = "1234567890";
                    dt.Rows[1]["Value"] = "12345678901";
                    dt.Rows[2]["Value"] = "1234567890";
                    int rowsAffected = db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, UpdateBehavior.Continue, batchSize);

                    // バッチ更新でも、失敗した行だけにエラーが設定され、成功した行は確定されること。
                    Assert.Equal(2, rowsAffected);
                    AssertRowSucceeded(dt.Rows[0]);
                    AssertRowFailed(dt.Rows[1]);
                    AssertRowSucceeded(dt.Rows[2]);
                }
                using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
                {
                    var dt = ds.Tables[0];

                    Assert.Equal("1234567890", dt.Rows[0]["Value"]);
                    Assert.Equal("Val2Update", dt.Rows[1]["Value"]);
                    Assert.Equal("1234567890", dt.Rows[2]["Value"]);
                }
            });

        [Fact]
        public void UpdateDataSetContinueMultipleErrors()
            => UpdateDataSetContinueMultipleErrorsCore("UpdateTestContinueMultipleErrors", null);

        [Fact]
        public void UpdateDataSetContinueMultipleErrorsBatch()
            => UpdateDataSetContinueMultipleErrorsCore("UpdateTestContinueMultipleErrorsBatch", 10);

        // 同時実行違反（例外ではなく更新件数 0）と主キー重複が混在しても、それぞれの行にエラーが設定されること。
        private void UpdateDataSetContinueMultipleErrorsCore(string tableName, int? batchSize)
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            PrepareUpdateTest(tableName, out var insertCommand, out var updateCommand, out var deleteCommand);
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                var dt = ds.Tables[0];

                // 読み込んだ後に別の更新で削除された行を更新する。
                db.ExecuteNonQuery(CommandType.Text, $"DELETE {tableName} WHERE Id = 1");
                dt.Rows[0]["Value"] = "Concur";
                dt.Rows[2]["Value"] = "Val3Update";

                var newrow = dt.NewRow();
                newrow["Id"] = 2;
                newrow["Value"] = "Dup";
                dt.Rows.Add(newrow);

                int rowsAffected = db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, UpdateBehavior.Continue, batchSize);

                Assert.Equal(1, rowsAffected);
                AssertRowFailed(dt.Rows[0]);
                AssertRowSucceeded(dt.Rows[1]);
                AssertRowSucceeded(dt.Rows[2]);
                AssertRowFailed(dt.Rows[3], DataRowState.Added);
            }
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                var dt = ds.Tables[0];

                Assert.Equal(2, dt.Rows.Count);
                Assert.Equal(2, dt.Rows[0]["Id"]);
                Assert.Equal("Val2", dt.Rows[0]["Value"]);
                Assert.Equal(3, dt.Rows[1]["Id"]);
                Assert.Equal("Val3Update", dt.Rows[1]["Value"]);
            }
        }

        [Fact]
        public void UpdateDataSet3()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            string tableName = "UpdateTest3";
            PrepareUpdateTest(tableName, out var insertCommand, out var updateCommand, out var deleteCommand);
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                var dt = ds.Tables[0];

                dt.Rows[1]["Value"] = "Val2Update";
                dt.Rows[2].Delete();

                var newrow = dt.NewRow();
                newrow["Id"] = 4;
                newrow["Value"] = "Val4";
                dt.Rows.Add(newrow);

                using var connection = db.CreateConnection();
                connection.Open();
                using var trans = connection.BeginTransaction();
                db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, trans);
                trans.Commit();
            }
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                var dt = ds.Tables[0];

                Assert.Equal(3, dt.Rows.Count);

                Assert.Equal("Val2Update", dt.Rows[1]["Value"]);
                Assert.Equal(4, dt.Rows[2]["Id"]);
                Assert.Equal("Val4", dt.Rows[2]["Value"]);

                dt.Rows[0]["Value"] = "1234567890";
                dt.Rows[1]["Value"] = "12345678901";
                dt.Rows[2]["Value"] = "1234567890";

                using var connection = db.CreateConnection();
                connection.Open();
                using var trans = connection.BeginTransaction();
                Assert.Throws<SqlException>(() => db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, trans));
            }
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                var dt = ds.Tables[0];

                Assert.Equal("Val1", dt.Rows[0]["Value"]);
                Assert.Equal("Val2Update", dt.Rows[1]["Value"]);
                Assert.Equal("Val4", dt.Rows[2]["Value"]);
            }
        }

        [Fact]
        public void UpdateDataSet4()
            => RunForEachBatchSize(batchSize =>
            {
                var db = new Database(ConnectionString, SqlClientFactory.Instance);
                string tableName = "UpdateTest4";
                PrepareUpdateTest(tableName, out var insertCommand, out var updateCommand, out var deleteCommand);
                using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
                {
                    var dt = ds.Tables[0];

                    dt.Rows[1]["Value"] = "Val2Update";
                    dt.Rows[2].Delete();

                    var newrow = dt.NewRow();
                    newrow["Id"] = 4;
                    newrow["Value"] = "Val4";
                    dt.Rows.Add(newrow);

                    using var connection = db.CreateConnection();
                    connection.Open();
                    using var trans = connection.BeginTransaction();
                    db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, trans, batchSize);
                    trans.Commit();
                }
                using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
                {
                    var dt = ds.Tables[0];

                    Assert.Equal(3, dt.Rows.Count);

                    Assert.Equal("Val2Update", dt.Rows[1]["Value"]);
                    Assert.Equal(4, dt.Rows[2]["Id"]);
                    Assert.Equal("Val4", dt.Rows[2]["Value"]);

                    dt.Rows[0]["Value"] = "1234567890";
                    dt.Rows[1]["Value"] = "12345678901";
                    dt.Rows[2]["Value"] = "1234567890";

                    using var connection = db.CreateConnection();
                    connection.Open();
                    using var trans = connection.BeginTransaction();
                    Assert.Throws<SqlException>(() => db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, trans, batchSize));
                }
                using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
                {
                    var dt = ds.Tables[0];

                    Assert.Equal("Val1", dt.Rows[0]["Value"]);
                    Assert.Equal("Val2Update", dt.Rows[1]["Value"]);
                    Assert.Equal("Val4", dt.Rows[2]["Value"]);
                }
            });

        [Fact]
        public void UpdateDataSetWithNullCommands()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            string tableName = "UpdateTestWithNullCommands";
            PrepareUpdateTest(tableName, out var insertCommand, out var updateCommand, out _);
            using var connection = db.CreateConnection();
            connection.Open();

            // 使わないコマンド（insert / delete）に null を渡しても更新できること。
            void Update(string value, Action<DataSet> update)
            {
                using var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id");
                ds.Tables[0].Rows[0]["Value"] = value;
                update(ds);
                Assert.Equal(value, db.ExecuteScalar(CommandType.Text, $"SELECT Value FROM {tableName} WHERE Id = 1"));
            }

            // 1
            Update("Standard", ds => db.UpdateDataSet(ds, "Table", null, updateCommand, null, UpdateBehavior.Standard));
            Update("Trans", ds => db.UpdateDataSet(ds, "Table", null, updateCommand, null, UpdateBehavior.Transactional));
            // 2
            Update("Batch", ds => db.UpdateDataSet(ds, "Table", null, updateCommand, null, UpdateBehavior.Standard, 10));
            // 3
            Update("Arg", ds =>
            {
                using var trans = connection.BeginTransaction();
                db.UpdateDataSet(ds, "Table", null, updateCommand, null, trans);
                trans.Commit();
            });
            // 4
            Update("ArgBatch", ds =>
            {
                using var trans = connection.BeginTransaction();
                db.UpdateDataSet(ds, "Table", null, updateCommand, null, trans, 10);
                trans.Commit();
            });

            // update に null を渡し、insert だけを使う。
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                var newrow = ds.Tables[0].NewRow();
                newrow["Id"] = 4;
                newrow["Value"] = "Val4";
                ds.Tables[0].Rows.Add(newrow);
                // 2
                db.UpdateDataSet(ds, "Table", insertCommand, null, null, UpdateBehavior.Standard, 10);
            }
            Assert.Equal("Val4", db.ExecuteScalar(CommandType.Text, $"SELECT Value FROM {tableName} WHERE Id = 4"));
        }

        [Fact]
        public void UpdateDataSetException()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            using var ds = new DataSet();
            using var connection = db.CreateConnection();
            connection.Open();
            using var trans = connection.BeginTransaction();
            // 1
            Assert.Throws<ArgumentNullException>("tableName", () => db.UpdateDataSet(null!, null!, null, null, null, UpdateBehavior.Standard));
            Assert.Throws<ArgumentException>("tableName", () => db.UpdateDataSet(null!, "", null, null, null, UpdateBehavior.Standard));
            Assert.Throws<ArgumentNullException>("dataSet", () => db.UpdateDataSet(null!, "test", null, null, null, UpdateBehavior.Standard));
            Assert.Throws<ArgumentException>(() => db.UpdateDataSet(ds, "test", null, null, null, UpdateBehavior.Standard));
            // 2
            Assert.Throws<ArgumentNullException>("tableName", () => db.UpdateDataSet(null!, null!, null, null, null, UpdateBehavior.Standard, 1));
            Assert.Throws<ArgumentException>("tableName", () => db.UpdateDataSet(null!, "", null, null, null, UpdateBehavior.Standard, 1));
            Assert.Throws<ArgumentNullException>("dataSet", () => db.UpdateDataSet(null!, "test", null, null, null, UpdateBehavior.Standard, 1));
            Assert.Throws<ArgumentException>(() => db.UpdateDataSet(ds, "test", null, null, null, UpdateBehavior.Standard, 1));
            // 3
            Assert.Throws<ArgumentNullException>("transaction", () => db.UpdateDataSet(null!, null!, null, null, null, null!));
            Assert.Throws<ArgumentNullException>("tableName", () => db.UpdateDataSet(null!, null!, null, null, null, trans));
            Assert.Throws<ArgumentException>("tableName", () => db.UpdateDataSet(null!, "", null, null, null, trans));
            Assert.Throws<ArgumentNullException>("dataSet", () => db.UpdateDataSet(null!, "test", null, null, null, trans));
            Assert.Throws<ArgumentException>(() => db.UpdateDataSet(ds, "test", null, null, null, trans));
            // 4
            Assert.Throws<ArgumentNullException>("transaction", () => db.UpdateDataSet(null!, null!, null, null, null, null!, 2));
            Assert.Throws<ArgumentNullException>("tableName", () => db.UpdateDataSet(null!, null!, null, null, null, trans, 2));
            Assert.Throws<ArgumentException>("tableName", () => db.UpdateDataSet(null!, "", null, null, null, trans, 2));
            Assert.Throws<ArgumentNullException>("dataSet", () => db.UpdateDataSet(null!, "test", null, null, null, trans, 2));
            Assert.Throws<ArgumentException>(() => db.UpdateDataSet(ds, "test", null, null, null, trans, 2));
        }

        [Fact]
        public void UpdateDataSetTransactionalInTransactionScope()
        {
            var db = new Database(ConnectionString, SqlClientFactory.Instance);
            string tableName = "UpdateTestTransactionScope";
            PrepareUpdateTest(tableName, out var insertCommand, out var updateCommand, out var deleteCommand);

            // Not completed: the update runs in the ambient transaction and is rolled back with it.
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                ds.Tables[0].Rows[0]["Value"] = "Val1Update";
                using (new System.Transactions.TransactionScope())
                {
                    db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, UpdateBehavior.Transactional);
                }
            }
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                Assert.Equal("Val1", ds.Tables[0].Rows[0]["Value"]);
            }

            // Completed: the update is committed with the ambient transaction.
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                ds.Tables[0].Rows[0]["Value"] = "Val1Update";
                using (var scope = new System.Transactions.TransactionScope())
                {
                    db.UpdateDataSet(ds, "Table", insertCommand, updateCommand, deleteCommand, UpdateBehavior.Transactional);
                    scope.Complete();
                }
            }
            using (var ds = db.ExecuteDataSet(CommandType.Text, $"SELECT * FROM {tableName} ORDER BY Id"))
            {
                Assert.Equal("Val1Update", ds.Tables[0].Rows[0]["Value"]);
            }
        }

        [Fact]
        public void UpdateDataSetTableNotFound()
        {
            var factory = new ConnectionRecordingFactory();
            var db = new Database(ConnectionString, factory);
            using var ds = new DataSet();
            ds.Tables.Add("Table");
            using var command = new SqlCommand();
            using var connection = new SqlConnection(ConnectionString);
            connection.Open();
            using var trans = connection.BeginTransaction();

            Assert.Throws<ArgumentException>("tableName", () => db.UpdateDataSet(ds, "NotExists", command, null, null, UpdateBehavior.Standard));
            Assert.Throws<ArgumentException>("tableName", () => db.UpdateDataSet(ds, "NotExists", command, null, null, UpdateBehavior.Transactional, 1));
            Assert.Throws<ArgumentException>("tableName", () => db.UpdateDataSet(ds, "NotExists", command, null, null, trans));
            Assert.Throws<ArgumentException>("tableName", () => db.UpdateDataSet(ds, "NotExists", command, null, null, trans, 2));
            // The arguments are checked before the connection is opened.
            Assert.Equal(0, factory.CreatedConnectionCount);
        }
    }
}
