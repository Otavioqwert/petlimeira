using PetLimeira.Models;

namespace PetLimeira.Services;

public sealed class ImportService
{
    public int ImportarClientes(string caminho, ClientesService servico)
    {
        var total = 0;
        foreach (var linha in File.ReadLines(caminho).Skip(1))
        {
            var colunas = linha.Split(','); if (colunas.Length < 4) continue;
            servico.Salvar(new Cliente { Nome = colunas[0].Trim(), Cpf = colunas[1].Trim(), Telefone = colunas[2].Trim(), Email = colunas[3].Trim() }); total++;
        }
        return total;
    }
}
