namespace PetLimeira.Models;

/// <summary>
/// Regras de aceitação da tela de cadastro de produtos.
/// As mensagens são exatamente as dos critérios de aceitação — não alterar
/// sem atualar a documentação de teste (CT01–CT05).
/// </summary>
public static class ValidacaoProduto
{
    // Regra 1 — o nome é obrigatório.
    public const string MsgNomeObrigatorio = "O nome é obrigatório.";

    // Regra 2 — o preço deve ser maior que zero.
    public const string MsgPrecoMaiorQueZero = "O preço deve ser maior que zero.";

    // Regra 3 — a quantidade não pode ser negativa (zero é permitido: "sem estoque").
    public const string MsgQuantidadeNegativa = "A quantidade não pode ser negativa.";

    // Regra 4 — mensagem de sucesso do cadastro (CT05).
    public const string MsgCadastroSucesso = "Produto cadastrado com sucesso!";

    /// <summary>Regra 1: retorna a mensagem de erro ou null se válido.</summary>
    public static string? ValidarNome(string? nome)
        => string.IsNullOrWhiteSpace(nome) ? MsgNomeObrigatorio : null;

    /// <summary>Regra 2: preço deve ser maior que zero (0 e negativos são rejeitados).</summary>
    public static string? ValidarPreco(decimal preco)
        => preco <= 0 ? MsgPrecoMaiorQueZero : null;

    /// <summary>Regra 3: quantidade não pode ser negativa (zero é aceito).</summary>
    public static string? ValidarQuantidade(decimal quantidade)
        => quantidade < 0 ? MsgQuantidadeNegativa : null;

    /// <summary>Aplica as três regras em ordem e retorna a primeira mensagem de erro (ou null).</summary>
    public static string? Validar(string? nome, decimal preco, decimal quantidade)
        => ValidarNome(nome)
           ?? ValidarPreco(preco)
           ?? ValidarQuantidade(quantidade);
}
