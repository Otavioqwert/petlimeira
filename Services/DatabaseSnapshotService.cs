using System.Text.Json;
using MySqlConnector;

namespace PetLimeira.Services;

public static class DatabaseSnapshotService
{
    public static async Task<string> GerarJsonAsync(CancellationToken cancellationToken = default)
    {
        using var connection = PetLimeira.Data.Database.OpenConnection();

        var tables = new Dictionary<string, object?>();

        await using (var tableCommand = connection.CreateCommand())
        {
            tableCommand.CommandText = """
                SELECT TABLE_NAME
                FROM information_schema.TABLES
                WHERE TABLE_SCHEMA = DATABASE()
                  AND TABLE_TYPE = 'BASE TABLE'
                ORDER BY TABLE_NAME
                """;

            await using var reader = await tableCommand.ExecuteReaderAsync(cancellationToken);
            var nomes = new List<string>();
            while (await reader.ReadAsync(cancellationToken))
                nomes.Add(reader.GetString(0));

            await reader.CloseAsync();

            foreach (var nomeTabela in nomes)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var colunas = await LerColunasAsync(connection, nomeTabela, cancellationToken);
                var fks = await LerForeignKeysAsync(connection, nomeTabela, cancellationToken);
                var rows = await LerDadosAsync(connection, nomeTabela, cancellationToken);

                foreach (var fk in fks)
                {
                    if (colunas.TryGetValue(fk.Coluna, out var coluna))
                    {
                        coluna.ForeignKeys ??= new List<object?>();
                        coluna.ForeignKeys.Add(new
                        {
                            table = fk.TabelaReferenciada,
                            column = fk.ColunaReferenciada,
                            constraint = fk.Constraint
                        });
                    }
                }

                tables[nomeTabela] = new
                {
                    columns = colunas.ToDictionary(
                        x => x.Key,
                        x => new
                        {
                            type = x.Value.Tipo,
                            nullable = x.Value.Nullable,
                            @default = x.Value.Default,
                            autoIncrement = x.Value.AutoIncrement,
                            primaryKey = x.Value.PrimaryKey,
                            unique = x.Value.Unique,
                            foreignKeys = x.Value.ForeignKeys
                        }),
                    rowCount = rows.Count,
                    rows
                };
            }
        }

        var resultado = new
        {
            database = "petlimeira",
            generatedAt = DateTime.UtcNow,
            tables
        };

        var pasta = Path.Combine(AppContext.BaseDirectory, "Data");
        Directory.CreateDirectory(pasta);

        var arquivo = Path.Combine(pasta, "petlimeira-reverso.json");
        var opcoes = new JsonSerializerOptions { WriteIndented = true };

        await File.WriteAllTextAsync(
            arquivo,
            JsonSerializer.Serialize(resultado, opcoes),
            cancellationToken);

        return arquivo;
    }

    private sealed class Coluna
    {
        public string Tipo { get; init; } = "";
        public bool Nullable { get; init; }
        public object? Default { get; init; }
        public bool AutoIncrement { get; init; }
        public bool PrimaryKey { get; init; }
        public bool Unique { get; init; }
        public List<object?>? ForeignKeys { get; set; }
    }

    private sealed record ForeignKey(
        string Coluna,
        string TabelaReferenciada,
        string ColunaReferenciada,
        string Constraint);

    private static async Task<Dictionary<string, Coluna>> LerColunasAsync(
        MySqlConnection connection, string tabela, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COLUMN_NAME, COLUMN_TYPE, IS_NULLABLE,
                   COLUMN_DEFAULT, EXTRA, COLUMN_KEY
            FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @table
            ORDER BY ORDINAL_POSITION
            """;
        command.Parameters.AddWithValue("@table", tabela);

        var result = new Dictionary<string, Coluna>(StringComparer.OrdinalIgnoreCase);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            result[reader.GetString(0)] = new Coluna
            {
                Tipo = reader.GetString(1),
                Nullable = reader.GetString(2).Equals("YES", StringComparison.OrdinalIgnoreCase),
                Default = reader.IsDBNull(3) ? null : reader.GetValue(3),
                AutoIncrement = reader.GetString(4).Contains("auto_increment", StringComparison.OrdinalIgnoreCase),
                PrimaryKey = reader.GetString(5).Equals("PRI", StringComparison.OrdinalIgnoreCase),
                Unique = reader.GetString(5).Equals("UNI", StringComparison.OrdinalIgnoreCase)
            };
        }

        return result;
    }

    private static async Task<List<ForeignKey>> LerForeignKeysAsync(
        MySqlConnection connection, string tabela, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COLUMN_NAME, REFERENCED_TABLE_NAME,
                   REFERENCED_COLUMN_NAME, CONSTRAINT_NAME
            FROM information_schema.KEY_COLUMN_USAGE
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @table
              AND REFERENCED_TABLE_NAME IS NOT NULL
            """;
        command.Parameters.AddWithValue("@table", tabela);

        var result = new List<ForeignKey>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
            result.Add(new ForeignKey(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3)));

        return result;
    }

    private static async Task<List<Dictionary<string, object?>>> LerDadosAsync(
        MySqlConnection connection, string tabela, CancellationToken cancellationToken)
    {
        var segura = tabela.Replace("`", "``");
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT * FROM `{segura}`";

        var result = new List<Dictionary<string, object?>>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            var linha = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < reader.FieldCount; i++)
            {
                object? valor = reader.IsDBNull(i) ? null : reader.GetValue(i);
                if (valor is byte[] bytes)
                    valor = Convert.ToBase64String(bytes);
                linha[reader.GetName(i)] = valor;
            }
            result.Add(linha);
        }

        return result;
    }
}
