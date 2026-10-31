using System.Data;
using System.Text;

namespace PetLimeira.Services;

public static class CsvCrudService
{
    public static void Exportar(string caminho, DataTable tabela, IReadOnlyList<CampoCrud> campos)
    {
        var linhas = new List<string> { string.Join(',', campos.Select(x => Escapar(x.Rotulo))) };
        linhas.AddRange(tabela.Rows.Cast<DataRow>().Select(linha => string.Join(',', campos.Select(x => Escapar(linha[x.Nome]?.ToString() ?? "")))));
        File.WriteAllLines(caminho, linhas, Encoding.UTF8);
    }
    public static IEnumerable<string[]> Ler(string caminho) => File.ReadLines(caminho).Skip(1).Where(x => !string.IsNullOrWhiteSpace(x)).Select(SepararLinha);
    private static string Escapar(string valor) => $"\"{valor.Replace("\"", "\"\"")}\"";
    internal static string[] SepararLinha(string linha)
    {
        var valores = new List<string>(); var atual = new StringBuilder(); var aspas = false;
        foreach (var caractere in linha)
        {
            if (caractere == '"') { aspas = !aspas; continue; }
            if (caractere == ',' && !aspas) { valores.Add(atual.ToString()); atual.Clear(); } else atual.Append(caractere);
        }
        valores.Add(atual.ToString()); return valores.ToArray();
    }
}
