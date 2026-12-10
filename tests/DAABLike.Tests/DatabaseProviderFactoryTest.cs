// .NET では public コンストラクターが Obsolete だが、その動作を確認するため警告を抑制する。
#pragma warning disable CS0618

namespace DAABLike.Tests
{
    public class DatabaseProviderFactoryTest
    {
        [Fact]
        public void Constructor()
        {
            Assert.Throws<ArgumentNullException>("defaultName", () => new DatabaseProviderFactory(null!));
            Assert.Throws<ArgumentException>("defaultName", () => new DatabaseProviderFactory(""));
        }

        [Fact]
        public void CreateDefault()
        {
            DatabaseProviderFactory factory;
            factory = new DatabaseProviderFactory();
#if NET
            Assert.Throws<InvalidOperationException>(factory.CreateDefault);
            factory = new DatabaseProviderFactory("NamedConnection");
            Assert.Throws<InvalidOperationException>(factory.CreateDefault);
#else
            Database db;
            db = factory.CreateDefault();
            Assert.Equal("default", db.ConnectionString);
            Assert.Equal(System.Data.SqlClient.SqlClientFactory.Instance, db.DbProviderFactory);

            factory = new DatabaseProviderFactory("NamedConnection");
            db = factory.CreateDefault();
            Assert.Equal("named", db.ConnectionString);
            Assert.Equal(System.Data.Odbc.OdbcFactory.Instance, db.DbProviderFactory);
#endif
        }

        [Fact]
        public void Create()
        {
            var factory = new DatabaseProviderFactory();
#if NET
            Assert.Throws<InvalidOperationException>(() => factory.Create("NamedConnection"));
            Assert.Throws<InvalidOperationException>(() => factory.Create("DefaultConnection"));
#else
            Database db;
            db = factory.Create("NamedConnection");
            Assert.Equal("named", db.ConnectionString);
            Assert.Equal(System.Data.Odbc.OdbcFactory.Instance, db.DbProviderFactory);
            db = factory.Create("DefaultConnection");
            Assert.Equal("default", db.ConnectionString);
            Assert.Equal(System.Data.SqlClient.SqlClientFactory.Instance, db.DbProviderFactory);
#endif
        }

        [Fact]
        public void CreateException()
        {
            var factory = new DatabaseProviderFactory();
            Assert.Throws<ArgumentNullException>("name", () => factory.Create(null!));
            Assert.Throws<InvalidOperationException>(() => factory.Create("test"));
        }

#if !NET
        [Fact]
        public void CreateWithoutProviderName()
        {
            var factory = new DatabaseProviderFactory();
            var ex = Assert.Throws<InvalidOperationException>(() => factory.Create("NoProviderConnection"));
            Assert.Contains("'NoProviderConnection'", ex.Message);
        }
#else
        // .NET では app.config の接続文字列を使わないため、テスト件数を net472 とそろえるための空のテスト。
        [Fact]
        public void CreateWithoutProviderName() { }
#endif
    }
}
