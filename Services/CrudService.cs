using System.Data;
using MySqlConnector;
using PetLimeira.Data;

namespace PetLimeira.Services;

public enum TipoCampo { Texto, Numero, Decimal, Data, DataHora, TextoLongo, Selecao, SelecaoRegistro }

/// <param name="TabelaOrigem">Tabela usada para popular o ComboBox (ex.: "clientes").</param>
/// <param name="ColunaId">Coluna gravada no banco (ex.: "id_cliente"). Padrão: o próprio Nome do campo.</param>
/// <param name="ColunaTexto">Coluna exibida ao usuário (ex.: "nome").</param>
/// <param name="FiltroColuna">Coluna da tabela FILHA usada para filtrar (ex.: "id_cliente" em pets).</param>
/// <param name="FiltroDependeDe">Nome do campo PAI no form (ex.: "id_cliente").</param>
/// <param name="PreencherCampo">Nome do campo DESTINO no form (ex.: "valor").</param>
/// <param name="PreencherColuna">Coluna da TABELA DE ORIGEM lida no preenchimento (ex.: "preco").</param>
public sealed record CampoCrud(
    string Nome,
    string Rotulo,
    TipoCampo Tipo = TipoCampo.Texto,
    bool Obrigatorio = false,
    int Decimais = 2,
    IReadOnlyList<string>? Opcoes = null,
    string? TabelaOrigem = null,
    string? ColunaId = null,
    string? ColunaTexto = null,

    // ◀ NOVO: filtro dependente (filho filtra pela escolha do pai)
    string? FiltroColuna = null,
    string? FiltroDependeDe = null,

    // ◀ NOVO: auto-preenchimento (copiar coluna da origem p/ outro campo)
    string? PreencherCampo = null,
    string? PreencherColuna = null,

    // ◀ TESTE: mínimo aceito pelo controle numérico na tela.
    // Permite digitar valor negativo quando a regra de negócio precisa
    // exibir a mensagem de erro (ex.: quantidade negativa → Regra 3).
    decimal Minimo = 0,

    // ◀ TESTE: campo numérico obrigatório que aceita zero (ex.: estoque = 0
    // significa "sem estoque" e é um valor válido; só o negativo é erro).
    bool AceitaZero = false);

public sealed record DefinicaoCrud(
    string Titulo,
    string Tabela,
    string Chave,
    IReadOnlyList<CampoCrud> Campos,
    bool ExclusaoLogica = true,

    // ◀ TESTE: mensagem exata exibida quando um registro é criado com sucesso.
    // Quando nula, mantém o texto padrão ("Registro adicionado: ID x").
    string? MensagemCriado = null);

public sealed record ResultadoSalvar(
    long Id,
    bool Criado,
    IReadOnlyList<string> CamposAlterados);

public sealed class CrudService
{
    private readonly DefinicaoCrud _definicao;

    public CrudService(DefinicaoCrud definicao) => _definicao = definicao;

    // Leitura direta do MySQL: o grid sempre reflete o que foi gravado.
    public DataTable Listar(string filtro = "") => Database.ListarTabela(_definicao.Tabela, filtro);

    public ResultadoSalvar SalvarEstado(
        IReadOnlyDictionary<string, object?> valores,
        long? id,
        IReadOnlyList<string> camposAlterados)
    {
        lock (DatabaseSync)
        {
            using var connection = Database.OpenConnection();

            if (id is null)
            {
                using var insert = connection.CreateCommand();
                var nomes = _definicao.Campos.Select(c => c.Nome).ToArray();
                insert.CommandText =
                    $"INSERT INTO `{_definicao.Tabela}` " +
                    $"({string.Join(", ", nomes.Select(n => $"`{n}`"))}) " +
                    $"VALUES ({string.Join(", ", nomes.Select(n => $"@{n}"))})";

                foreach (var campo in _definicao.Campos)
                {
                    valores.TryGetValue(campo.Nome, out var valor);
                    insert.Parameters.AddWithValue($"@{campo.Nome}", valor ?? DBNull.Value);
                }

                insert.ExecuteNonQuery();
                var novoId = checked((long)insert.LastInsertedId);
                if (novoId <= 0)
                    throw new InvalidOperationException("O MySQL não retornou um ID válido para o registro criado.");

                return new ResultadoSalvar(novoId, true, nomes);
            }

            if (camposAlterados.Count == 0)
                return new ResultadoSalvar(id.Value, false, Array.Empty<string>());

            using var update = connection.CreateCommand();
            update.CommandText =
                $"UPDATE `{_definicao.Tabela}` SET " +
                string.Join(", ", camposAlterados.Select(nome => $"`{nome}`=@{nome}")) +
                $" WHERE `{_definicao.Chave}`=@id";
            update.Parameters.AddWithValue("@id", id.Value);

            foreach (var nome in camposAlterados)
            {
                valores.TryGetValue(nome, out var valor);
                update.Parameters.AddWithValue($"@{nome}", valor ?? DBNull.Value);
            }

            var afetadas = update.ExecuteNonQuery();
            if (afetadas == 0)
                throw new InvalidOperationException($"Nenhum registro de {_definicao.Titulo} foi atualizado para o ID {id.Value}.");

            return new ResultadoSalvar(id.Value, false, camposAlterados.ToArray());
        }
    }

    public long Salvar(IReadOnlyDictionary<string, object?> valores, long? id)
    {
        var campos = _definicao.Campos.Select(c => c.Nome).ToArray();
        return SalvarEstado(valores, id, campos).Id;
    }

    /// <summary>
    /// Insere várias linhas em uma única transação (importação de CSV).
    /// Ou todas entram, ou nenhuma: evita importação pela metade.
    /// </summary>
    public int InserirLote(IReadOnlyList<IReadOnlyDictionary<string, object?>> registros)
    {
        if (registros.Count == 0) return 0;

        var nomes = _definicao.Campos.Select(c => c.Nome).ToArray();

        lock (DatabaseSync)
        {
            using var connection = Database.OpenConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                foreach (var valores in registros)
                {
                    using var insert = connection.CreateCommand();
                    insert.Transaction = transaction;
                    insert.CommandText =
                        $"INSERT INTO `{_definicao.Tabela}` " +
                        $"({string.Join(", ", nomes.Select(n => $"`{n}`"))}) " +
                        $"VALUES ({string.Join(", ", nomes.Select(n => $"@{n}"))})";

                    foreach (var campo in _definicao.Campos)
                    {
                        valores.TryGetValue(campo.Nome, out var valor);
                        insert.Parameters.AddWithValue($"@{campo.Nome}", valor ?? DBNull.Value);
                    }

                    insert.ExecuteNonQuery();
                }

                transaction.Commit();
                return registros.Count;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
    }

    public void Excluir(long id)
    {
        lock (DatabaseSync)
        {
            using var connection = Database.OpenConnection();
            using var command = connection.CreateCommand();
            command.CommandText = _definicao.ExclusaoLogica
                ? $"UPDATE `{_definicao.Tabela}` SET `ativo`=0 WHERE `{_definicao.Chave}`=@id"
                : $"DELETE FROM `{_definicao.Tabela}` WHERE `{_definicao.Chave}`=@id";
            command.Parameters.AddWithValue("@id", id);

            if (command.ExecuteNonQuery() == 0)
                throw new InvalidOperationException($"Nenhum registro de {_definicao.Titulo} foi encontrado para exclusão.");
        }
    }

    public void Reativar(long id)
    {
        if (!_definicao.ExclusaoLogica)
            throw new InvalidOperationException($"A tabela {_definicao.Tabela} não utiliza exclusão lógica.");

        lock (DatabaseSync)
        {
            using var connection = Database.OpenConnection();
            using var command = connection.CreateCommand();
            command.CommandText = $"UPDATE `{_definicao.Tabela}` SET `ativo`=1 WHERE `{_definicao.Chave}`=@id";
            command.Parameters.AddWithValue("@id", id);

            if (command.ExecuteNonQuery() == 0)
                throw new InvalidOperationException($"Nenhum registro de {_definicao.Titulo} foi encontrado para reativação.");
        }
    }

    private static readonly object DatabaseSync = new();
}