using System.Data;
using System.Text;

namespace PetLimeira.Services;

/// <summary>
/// Mantém um CSV espelho para cada cadastro. O arquivo é criado somente no
/// primeiro salvamento. Se já existir, o mesmo arquivo é atualizado sem criar
/// uma segunda cópia e seu cabeçalho é preservado.
/// </summary>
public static class AutoCsvService
{
    private static string DiretorioCsv => Path.Combine(AppContext.BaseDirectory, "Data", "CSV");

    public static string Sincronizar(
        string tabela,
        string chave,
        DataTable dados,
        IReadOnlyList<CampoCrud> campos)
    {
        Directory.CreateDirectory(DiretorioCsv);
        var caminho = Path.Combine(DiretorioCsv, $"{tabela}.csv");

        if (!File.Exists(caminho))
        {
            CsvCrudService.Exportar(caminho, dados, campos);
            return caminho;
        }

        // O arquivo já existe: preserva exatamente o cabeçalho atual e usa
        // os dados atuais do MySQL para preencher/atualizar o mesmo arquivo.
        AtualizarExistente(caminho, dados, campos);
        return caminho;
    }

    private static void AtualizarExistente(
        string caminho,
        DataTable dados,
        IReadOnlyList<CampoCrud> campos)
    {
        var linhasArquivo = File.ReadAllLines(caminho, Encoding.UTF8);
        var cabecalhoOriginal = linhasArquivo.Length > 0 ? linhasArquivo[0] : string.Empty;
        var cabecalho = CsvCrudService.SepararLinha(cabecalhoOriginal);
        if (cabecalho.Length == 0)
        {
            CsvCrudService.Exportar(caminho, dados, campos);
            return;
        }

        var mapa = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var campo in campos)
        {
            mapa[campo.Nome] = campo.Nome;
            mapa[campo.Rotulo] = campo.Nome;
        }

        var valores = new List<string> { cabecalhoOriginal };
        foreach (DataRow linha in dados.Rows)
        {
            var camposLinha = cabecalho.Select(nomeCabecalho =>
            {
                if (!mapa.TryGetValue(nomeCabecalho.Trim(), out var nomeCampo))
                    return "";

                return linha.Table.Columns.Contains(nomeCampo)
                    ? Escapar(linha[nomeCampo] == DBNull.Value ? "" : Convert.ToString(linha[nomeCampo]) ?? "")
                    : "";
            });

            valores.Add(string.Join(',', camposLinha));
        }

        File.WriteAllLines(caminho, valores, new UTF8Encoding(true));
    }

    private static string Escapar(string valor) => $"\"{valor.Replace("\"", "\"\"")}\"";
}
