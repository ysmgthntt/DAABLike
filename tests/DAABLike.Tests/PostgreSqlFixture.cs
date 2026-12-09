using Npgsql;
using Testcontainers.PostgreSql;

namespace DAABLike.Tests
{
    public class PostgreSqlFixture : IAsyncLifetime
    {
        private readonly PostgreSqlContainer _postgreSqlContainer = new PostgreSqlBuilder("postgres:17-alpine").Build();

        public async ValueTask InitializeAsync()
        {
            await _postgreSqlContainer.StartAsync();

            using var connection = new NpgsqlConnection(ConnectionString);
            await connection.OpenAsync();

            using var command = new NpgsqlCommand("", connection);
            command.CommandText = "CREATE TABLE test_table (id INT PRIMARY KEY, value VARCHAR(10))";
            await command.ExecuteNonQueryAsync();
            for (int i = 1; i <= 3; i++)
            {
                command.CommandText = $"INSERT INTO test_table (id, value) VALUES ({i}, 'Val{i}')";
                await command.ExecuteNonQueryAsync();
            }

            command.CommandText = @"
CREATE PROCEDURE update_test_data(p_id INT, p_value VARCHAR(10))
LANGUAGE SQL
AS $$
  UPDATE test_table
     SET value = p_value
   WHERE id = p_id;
$$;
";
            await command.ExecuteNonQueryAsync();
        }

        public ValueTask DisposeAsync()
            => _postgreSqlContainer.DisposeAsync();

        public string ConnectionString => _postgreSqlContainer.GetConnectionString();
    }
}
