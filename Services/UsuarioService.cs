using PetLimeira.Data;
using PetLimeira.Models;

namespace PetLimeira.Services;

/// <summary>
/// CRUD da tabela `usuarios`. Toda senha passa por HashService.Sha256
/// antes de tocar o banco — o texto puro nunca é persistido.
/// </summary>
public static class UsuarioService
{
    // ─── Leitura ──────────────────────────────────────
    public static List<Usuario> Listar(bool incluirInativos = false)
    {
        var lista = new List<Usuario>();
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = incluirInativos
            ? "SELECT id_usuario, usuario, senha, ativo FROM usuarios ORDER BY usuario"
            : "SELECT id_usuario, usuario, senha, ativo FROM usuarios WHERE ativo=1 ORDER BY usuario";

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            lista.Add(new Usuario
            {
                id_usuario = reader.GetInt64(0),
                usuario    = reader.GetString(1),
                Senha      = reader.GetString(2),
                Ativo      = reader.GetBoolean(3)
            });
        }
        return lista;
    }

    public static Usuario? BuscarPorId(long id)
    {
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id_usuario, usuario, senha, ativo FROM usuarios WHERE id_usuario=@id LIMIT 1";
        cmd.Parameters.AddWithValue("@id", id);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;

        return new Usuario
        {
            id_usuario = reader.GetInt64(0),
            usuario    = reader.GetString(1),
            Senha      = reader.GetString(2),
            Ativo      = reader.GetBoolean(3)
        };
    }

    public static bool Existe(string login, long? ignorarId = null)
    {
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = ignorarId is null
            ? "SELECT COUNT(*) FROM usuarios WHERE usuario=@u"
            : "SELECT COUNT(*) FROM usuarios WHERE usuario=@u AND id_usuario<>@id";
        cmd.Parameters.AddWithValue("@u", login);
        if (ignorarId is long id) cmd.Parameters.AddWithValue("@id", id);

        return Convert.ToInt64(cmd.ExecuteScalar()) > 0;
    }

    // ─── Criar ────────────────────────────────────────
    /// <summary>Cria um usuário. A senha é hasheada aqui dentro.</summary>
    public static long Criar(string login, string senha, bool ativo = true)
    {
        var hash = HashService.Sha256(senha);

        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText =
            "INSERT INTO usuarios (usuario, senha, ativo) " +
            "VALUES (@u, @s, @a); " +
            "SELECT LAST_INSERT_ID();";
        cmd.Parameters.AddWithValue("@u", login);
        cmd.Parameters.AddWithValue("@s", hash);
        cmd.Parameters.AddWithValue("@a", ativo ? 1 : 0);

        return Convert.ToInt64(cmd.ExecuteScalar());
    }

    // ─── Atualizar dados (sem mexer na senha) ─────────
    public static void AtualizarDados(long id, string login, bool ativo)
    {
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText =
            "UPDATE usuarios SET usuario=@u, ativo=@a WHERE id_usuario=@id";
        cmd.Parameters.AddWithValue("@u", login);
        cmd.Parameters.AddWithValue("@a", ativo ? 1 : 0);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    // ─── Trocar senha ─────────────────────────────────
    /// <summary>Troca a senha. Hasheia antes de gravar.</summary>
    public static void TrocarSenha(long id, string novaSenha)
    {
        var hash = HashService.Sha256(novaSenha);

        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE usuarios SET senha=@s WHERE id_usuario=@id";
        cmd.Parameters.AddWithValue("@s", hash);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    // ─── Soft delete / reativar ───────────────────────
    public static void Desativar(long id) => DefinirAtivo(id, false);
    public static void Reativar(long id)  => DefinirAtivo(id, true);

    private static void DefinirAtivo(long id, bool ativo)
    {
        using var conn = Database.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE usuarios SET ativo=@a WHERE id_usuario=@id";
        cmd.Parameters.AddWithValue("@a", ativo ? 1 : 0);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }
}