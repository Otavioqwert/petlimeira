using PetLimeira.Models;

namespace PetLimeira.Services;

/// <summary>
/// Regras de negócio para criação de usuários.
/// <para>
/// Separa a <b>lógica</b> (validação, duplicidade, chamada ao banco) da
/// <b>aparência</b> (o formulário WinForms). Assim, o form só coleta os
/// dados e exibe o resultado — nada de regra dentro do <c>OnClick</c>.
/// </para>
/// <para>
/// Toda operação retorna um <see cref="ResultadoUsuario"/>, que diz se deu
/// certo, qual a mensagem de erro (se houver) e o ID criado.
/// </para>
/// </summary>
public sealed class UserClass
{
    /// <summary>Comprimento mínimo do login.</summary>
    public const int LoginMinimo = 3;

    /// <summary>Comprimento mínimo da senha.</summary>
    public const int SenhaMinima = 4;

    /// <summary>
    /// Cria um usuário validando login, senha e confirmação, checando
    /// duplicidade e gravando no banco com hash SHA-256.
    /// </summary>
    /// <param name="login">Nome de usuário desejado.</param>
    /// <param name="senha">Senha em texto puro.</param>
    /// <param name="confirmar">Repetição da senha, para conferência.</param>
    /// <param name="ativo">Se o usuário poderá autenticar imediatamente.</param>
    /// <returns>
    /// Um <see cref="ResultadoUsuario"/> com <c>Sucesso = true</c> e o
    /// <c>Id</c> gerado, ou <c>Sucesso = false</c> e uma <c>Mensagem</c>
    /// explicando o motivo.
    /// </returns>
    /// <example>
    /// <code>
    /// var user = new UserClass();
    /// var r = user.Criar("joao", "1234", "1234", ativo: true);
    /// if (!r.Sucesso) MessageBox.Show(r.Mensagem);
    /// </code>
    /// </example>
    public ResultadoUsuario Criar(string login, string senha, string confirmar, bool ativo)
    {
        // ── 1. Normalização ───────────────────────────
        login = (login ?? "").Trim();
        senha = senha ?? "";
        confirmar = confirmar ?? "";

        // ── 2. Validações de forma ────────────────────
        var erro = Validar(login, senha, confirmar);
        if (erro is not null)
            return ResultadoUsuario.Falha(erro);

        // ── 3. Regra de negócio: duplicidade ──────────
        try
        {
            if (UsuarioService.Existe(login))
                return ResultadoUsuario.Falha("Já existe um usuário com esse login.");
        }
        catch (Exception ex)
        {
            return ResultadoUsuario.Falha("Falha ao consultar o banco: " + ex.Message);
        }

        // ── 4. Persistência ───────────────────────────
        try
        {
            var id = UsuarioService.Criar(login, senha, ativo);
            return ResultadoUsuario.Ok(id, $"Usuário \"{login}\" criado com sucesso.");
        }
        catch (Exception ex)
        {
            return ResultadoUsuario.Falha("Falha ao criar usuário: " + ex.Message);
        }
    }

    /// <summary>
    /// Valida os campos sem tocar no banco. Útil para habilitar/desabilitar
    /// o botão de salvar em tempo real.
    /// </summary>
    /// <returns><c>null</c> se tudo OK; mensagem de erro caso contrário.</returns>
    public string? Validar(string login, string senha, string confirmar)
    {
        login = (login ?? "").Trim();
        senha = senha ?? "";
        confirmar = confirmar ?? "";

        if (login.Length < LoginMinimo)
            return $"Usuário precisa ter ao menos {LoginMinimo} caracteres.";

        if (login.Contains(' '))
            return "Usuário não pode conter espaços.";

        if (senha.Length < SenhaMinima)
            return $"Senha precisa ter ao menos {SenhaMinima} caracteres.";

        if (senha != confirmar)
            return "As senhas não coincidem.";

        return null;
    }
}

/// <summary>
/// Resultado de uma operação de <see cref="UserClass"/>.
/// Evita o uso de exceções para erros de fluxo esperado (validação, duplicidade).
/// </summary>
public sealed class ResultadoUsuario
{
    /// <summary>Se a operação foi concluída com sucesso.</summary>
    public bool Sucesso { get; private init; }

    /// <summary>Mensagem de sucesso ou de erro, pronta para exibir.</summary>
    public string Mensagem { get; private init; } = "";

    /// <summary>ID gerado no banco, quando <see cref="Sucesso"/> é <c>true</c>.</summary>
    public long? Id { get; private init; }

    /// <summary>Cria um resultado de sucesso.</summary>
    public static ResultadoUsuario Ok(long id, string mensagem) => new()
    {
        Sucesso = true,
        Id = id,
        Mensagem = mensagem
    };

    /// <summary>Cria um resultado de falha.</summary>
    public static ResultadoUsuario Falha(string mensagem) => new()
    {
        Sucesso = false,
        Mensagem = mensagem
    };
}