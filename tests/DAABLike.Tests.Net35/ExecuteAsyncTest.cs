#pragma warning disable IDE0130
namespace DAABLike.Tests
{
    // .NET 3.5 には非同期 API がないため、テスト件数を DAABLike.Tests（net472）とそろえるための空のテスト。
    // テストメソッドは tests/DAABLike.Tests/ExecuteAsyncTest.cs と同じ名前・同じ数にする。
    partial class DatabaseAccessTest
    {
        [Fact]
        public void ExecuteNonQueryAsync1() { }

        [Fact]
        public void ExecuteNonQueryAsync2() { }

        [Fact]
        public void ExecuteNonQueryAsync3() { }

        [Fact]
        public void ExecuteNonQueryAsync4() { }

        [Fact]
        public void ExecuteNonQueryAsync5() { }

        [Fact]
        public void ExecuteNonQueryAsync6() { }

        [Fact]
        public void ExecuteNonQueryAsync7() { }

        [Fact]
        public void ExecuteNonQueryAsync8() { }

        [Fact]
        public void ExecuteReaderAsync1() { }

        [Fact]
        public void ExecuteReaderAsync2() { }

        [Fact]
        public void ExecuteReaderAsync3() { }

        [Fact]
        public void ExecuteReaderAsync4() { }

        [Fact]
        public void ExecuteReaderAsync5() { }

        [Fact]
        public void ExecuteReaderAsync6() { }

        [Fact]
        public void ExecuteReaderAsync7() { }

        [Fact]
        public void ExecuteReaderAsync8() { }

        [Fact]
        public void ExecuteScalarAsync1() { }

        [Fact]
        public void ExecuteScalarAsync2() { }

        [Fact]
        public void ExecuteScalarAsync3() { }

        [Fact]
        public void ExecuteScalarAsync4() { }

        [Fact]
        public void ExecuteScalarAsync5() { }

        [Fact]
        public void ExecuteScalarAsync6() { }

        [Fact]
        public void ExecuteScalarAsync7() { }

        [Fact]
        public void ExecuteScalarAsync8() { }

        [Fact]
        public void ExecuteNonQueryAsyncException() { }

        [Fact]
        public void TransactionOverloadsReturnArgumentExceptionInTask() { }

        [Fact]
        public void ExecuteNonQueryAsyncOutputParameter() { }

        [Fact]
        public void ExecuteNonQueryAsyncClosesConnection() { }

        [Fact]
        public void ExecuteScalarAsyncClosesConnection() { }

        [Fact]
        public void ExecuteReaderAsyncClosesConnectionOnDispose() { }

        [Fact]
        public void ExecuteReaderAsyncWithTransactionKeepsConnectionOpen() { }

        [Fact]
        public void ExecuteReaderAsyncClosesConnectionOnError() { }

        [Fact]
        public void ExecuteReaderAsyncException() { }

        [Fact]
        public void ExecuteScalarAsyncException() { }

        [Fact]
        public void ExecuteNonQueryAsyncCanceled() { }

        [Fact]
        public void ExecuteReaderAsyncCanceled() { }

        [Fact]
        public void ExecuteScalarAsyncCanceled() { }

        [Fact]
        public void ExecuteNonQueryAsyncCanceledAfterOpen() { }

        [Fact]
        public void ExecuteReaderAsyncCanceledAfterOpen() { }

        [Fact]
        public void ExecuteScalarAsyncCanceledAfterOpen() { }
    }
}
