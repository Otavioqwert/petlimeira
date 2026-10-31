using PetLimeira.Data;
using PetLimeira.Models;

namespace PetLimeira.Services;

public sealed class ClientesService
{
    public List<Cliente> Listar(string? filtro = null)
    {
        using var connection = Database.OpenConnection(); using var command = connection.CreateCommand();
        command.CommandText = "SELECT nome, cpf, telefone, email FROM clientes WHERE ativo=1 AND (@filtro='' OR nome LIKE @busca OR cpf LIKE @busca OR telefone LIKE @busca) ORDER BY nome";
        command.Parameters.AddWithValue("@filtro", filtro?.Trim() ?? ""); command.Parameters.AddWithValue("@busca", $"%{filtro?.Trim() ?? ""}%");
        using var reader = command.ExecuteReader(); var lista = new List<Cliente>();
        var nome = reader.GetOrdinal("nome"); var cpf = reader.GetOrdinal("cpf"); var telefone = reader.GetOrdinal("telefone"); var email = reader.GetOrdinal("email");
        while (reader.Read()) lista.Add(new Cliente { Nome = reader.GetString(nome), Cpf = reader.IsDBNull(cpf) ? "" : reader.GetString(cpf), Telefone = reader.IsDBNull(telefone) ? "" : reader.GetString(telefone), Email = reader.IsDBNull(email) ? "" : reader.GetString(email) });
        return lista;
    }
    public void Salvar(Cliente cliente)
    {
        using var connection = Database.OpenConnection(); using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO clientes (nome,cpf,telefone,email) VALUES (@nome,NULLIF(@cpf,''),NULLIF(@telefone,''),NULLIF(@email,'')) ON DUPLICATE KEY UPDATE nome=@nome,telefone=NULLIF(@telefone,''),email=NULLIF(@email,''),ativo=1";
        command.Parameters.AddWithValue("@nome", cliente.Nome.Trim()); command.Parameters.AddWithValue("@cpf", cliente.Cpf.Trim()); command.Parameters.AddWithValue("@telefone", cliente.Telefone.Trim()); command.Parameters.AddWithValue("@email", cliente.Email.Trim()); command.ExecuteNonQuery();
    }
    public void Excluir(Cliente cliente)
    {
        using var connection = Database.OpenConnection(); using var command = connection.CreateCommand(); command.CommandText = "UPDATE clientes SET ativo=0 WHERE (@cpf<>'' AND cpf=@cpf) OR (@cpf='' AND nome=@nome)";
        command.Parameters.AddWithValue("@cpf", cliente.Cpf.Trim()); command.Parameters.AddWithValue("@nome", cliente.Nome.Trim()); command.ExecuteNonQuery();
    }
}
