using System.Data;
using System.Text.Json;

namespace PetLimeira.Data;

/// <summary>
/// Leitura do último snapshot gerado por Data/X.js.
/// Não mantém cache de longa duração: cada chamada abre o JSON atual do disco.
/// </summary>
public static class JsonDataService
{
    private static readonly JsonSerializerOptions Opcoes = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static DataTable Listar(string tabela, string filtro = "")
    {
        var caminho = Path.Combine(AppContext.BaseDirectory, "Data", "petlimeira-reverso.json");
        if (!File.Exists(caminho))
            throw new FileNotFoundException(
                "O snapshot petlimeira-reverso.json não foi encontrado. Clique em 'Atualizar aplicação' para executar o X.js.",
                caminho);

        using var stream = File.OpenRead(caminho);
        using var documento = JsonDocument.Parse(stream);

        if (!documento.RootElement.TryGetProperty("tables", out var tables) ||
            !tables.TryGetProperty(tabela, out var dadosTabela))
            throw new InvalidDataException($"A tabela '{tabela}' não existe no snapshot petlimeira-reverso.json.");

        var resultado = new DataTable(tabela);

        if (dadosTabela.TryGetProperty("columns", out var colunas) &&
            colunas.ValueKind == JsonValueKind.Object)
        {
            foreach (var coluna in colunas.EnumerateObject())
                resultado.Columns.Add(coluna.Name, typeof(object));
        }

        if (!dadosTabela.TryGetProperty("rows", out var rows) || rows.ValueKind != JsonValueKind.Array)
            return resultado;

        foreach (var row in rows.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Object)
                continue;

            if (resultado.Columns.Count == 0)
            {
                foreach (var propriedade in row.EnumerateObject())
                    resultado.Columns.Add(propriedade.Name, typeof(object));
            }

            if (!string.IsNullOrWhiteSpace(filtro) && !LinhaContem(row, filtro))
                continue;

            var dataRow = resultado.NewRow();
            foreach (DataColumn coluna in resultado.Columns)
            {
                if (!row.TryGetProperty(coluna.ColumnName, out var valor))
                {
                    dataRow[coluna] = DBNull.Value;
                    continue;
                }

                dataRow[coluna] = ConverterJson(valor) ?? DBNull.Value;
            }

            resultado.Rows.Add(dataRow);
        }

        return resultado;
    }

    private static bool LinhaContem(JsonElement row, string filtro)
    {
        foreach (var propriedade in row.EnumerateObject())
        {
            var texto = propriedade.Value.ValueKind switch
            {
                JsonValueKind.Null => "",
                JsonValueKind.String => propriedade.Value.GetString() ?? "",
                _ => propriedade.Value.ToString()
            };

            if (texto.Contains(filtro, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static object? ConverterJson(JsonElement valor)
    {
        return valor.ValueKind switch
        {
            JsonValueKind.Null => null,
            JsonValueKind.String => valor.GetString(),
            JsonValueKind.Number when valor.TryGetInt64(out var inteiro) => inteiro,
            JsonValueKind.Number when valor.TryGetDecimal(out var decimalValue) => decimalValue,
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => valor.ToString()
        };
    }
}
