#pragma warning disable IDE0130
namespace DAABLike.Tests
{
    // .NET 3.5 では PostgreSQL（Npgsql）を使えないため、テスト件数を DAABLike.Tests（net472）とそろえるための空のテスト。
    // テストメソッドは tests/DAABLike.Tests/PostgreSqlTest.cs と同じ名前・同じ数にする。
    public class PostgreSqlTest
    {
        [Fact]
        public void DiscoverParameters() { }

        [Fact]
        public void AssignParameters() { }

        [Fact]
        public void AssignParametersException() { }

        [Fact]
        public void ExecuteNonQuery() { }
    }
}
