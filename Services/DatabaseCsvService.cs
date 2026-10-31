using System.Data;
using MySqlConnector;
using PetLimeira.Data;

namespace PetLimeira.Services;

public sealed class DatabaseCsvService
{
    private static readonly HashSet<string> TabelasPermitidas = new(StringComparer.OrdinalIgnoreCase)
    { "clientes", "pets", "fornecedores", "produtos", "servicos", "funcionarios", "agendamentos" };

    public DataTable LerTabela(string tabela)
    {
        ValidarTabela(tabela);
        using var connection = Database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT * FROM `{tabela}`";
        using var reader = command.ExecuteReader();
        var dt = new DataTable(); dt.Load(reader); return dt;
    }

    public string[] ObterColunas(string tabela)
    {
        ValidarTabela(tabela);
        using var connection = Database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=@t ORDER BY ORDINAL_POSITION";
        command.Parameters.AddWithValue("@t", tabela);
        using var reader = command.ExecuteReader();
        var colunas = new List<string>(); while (reader.Read()) colunas.Add(reader.GetString(0)); return colunas.ToArray();
    }

    public int Importar(string tabela, string caminho)
    {
        ValidarTabela(tabela);
        var chavePrimaria = tabela.ToLowerInvariant() switch
        {
            "clientes" => "id_cliente",
            "pets" => "id_pet",
            "fornecedores" => "id_fornecedor",
            "produtos" => "id_produto",
            "servicos" => "id_servico",
            "funcionarios" => "id_funcionario",
            "agendamentos" => "id_agendamento",
            _ => ""
        };
        var colunasBanco = ObterColunas(tabela).Where(x => !string.Equals(x, chavePrimaria, StringComparison.OrdinalIgnoreCase)).ToArray();
        var linhas = CsvCrudService.Ler(caminho).ToList();
        if (linhas.Count == 0) return 0;
        var cabecalho = File.ReadLines(caminho).First().Split(',').Select(x => x.Trim().Trim('"')).ToArray();
        var colunas = cabecalho.Where(x => colunasBanco.Contains(x, StringComparer.OrdinalIgnoreCase)).ToArray();
        if (colunas.Length == 0) throw new InvalidDataException("O cabeçalho do CSV não contém colunas reconhecidas para a tabela selecionada.");

        using var connection = Database.OpenConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            var total = 0;
            foreach (var linha in linhas)
            {
                var valores = new Dictionary<string, string?>();
                for (var i = 0; i < cabecalho.Length && i < linha.Length; i++) valores[cabecalho[i]] = linha[i];
                using var command = connection.CreateCommand(); command.Transaction = transaction;
                command.CommandText = $"INSERT INTO `{tabela}` ({string.Join(",", colunas.Select(x => $"`{x}`"))}) VALUES ({string.Join(",", colunas.Select(x => "@" + x))})";
                foreach (var coluna in colunas) command.Parameters.AddWithValue("@" + coluna, valores.TryGetValue(coluna, out var v) && !string.IsNullOrWhiteSpace(v) ? v : DBNull.Value);
                command.ExecuteNonQuery(); total++;
            }
            transaction.Commit(); return total;
        }
        catch { transaction.Rollback(); throw; }
    }

    private static void ValidarTabela(string tabela) { if (!TabelasPermitidas.Contains(tabela)) throw new ArgumentException("Tabela não permitida."); }
}
