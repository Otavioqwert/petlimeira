using System.Text;
using PetLimeira.Models;

namespace PetLimeira.Services;

public sealed class ExportService
{
    public void ExportarClientes(string caminho, IEnumerable<Cliente> clientes)
    {
        var linhas = new List<string> { "Nome,CPF,Telefone,Email" };
        linhas.AddRange(clientes.Select(x => string.Join(',', Esc(x.Nome), Esc(x.Cpf), Esc(x.Telefone), Esc(x.Email)))); File.WriteAllLines(caminho, linhas, Encoding.UTF8);
    }
    private static string Esc(string texto) => $"\"{texto.Replace("\"", "\"\"")}\"";
}
