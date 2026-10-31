using PetLimeira.Forms;
using PetLimeira.Models;
using PetLimeira.Services;

namespace PetLimeira.Forms.Cadastro;

public sealed class EstoqueForm : CrudForm
{
    public EstoqueForm() : base(new DefinicaoCrud("Estoque", "produtos", "id_produto", new[]
    {
        // Fornecedor: mostra a razão social, grava o id_fornecedor.
        new CampoCrud("id_fornecedor", "Fornecedor", TipoCampo.SelecaoRegistro,
            TabelaOrigem: "fornecedores", ColunaId: "id_fornecedor", ColunaTexto: "razao_social"),

        new CampoCrud("nome", "Nome do produto", TipoCampo.Texto, true),
        new CampoCrud("categoria", "Categoria"),
        new CampoCrud("codigo_barras", "Código de barras"),
        new CampoCrud("unidade", "Unidade", TipoCampo.Texto, true),
        // ◀ TESTE Regra 3: Minimo negativo deixa o usuário DIGITAR quantidade
        // negativa para que a validação exiba "A quantidade não pode ser negativa."
        // (com Minimum = 0 o NumericUpDown bloqueava o valor e o CT04 não rodava).
        // AceitaZero: estoque 0 = "sem estoque" é um valor válido (não é erro).
        new CampoCrud("estoque", "Quantidade em estoque", TipoCampo.Decimal, true, 3,
            Minimo: -999999m, AceitaZero: true),
        new CampoCrud("estoque_minimo", "Estoque mínimo", TipoCampo.Decimal, true, 3,
            AceitaZero: true),
        new CampoCrud("preco_custo", "Preço de custo", TipoCampo.Decimal, true),
        // ◀ TESTE Regra 2: aceita digitar 0 ou negativo para exibir
        // "O preço deve ser maior que zero." (0 e negativos são rejeitados).
        new CampoCrud("preco_venda", "Preço de venda", TipoCampo.Decimal, true,
            Minimo: -999999m),
        new CampoCrud("observacoes", "Observações", TipoCampo.TextoLongo)
    },
    MensagemCriado: ValidacaoProduto.MsgCadastroSucesso))
    { }

    /// <summary>
    /// Regras 1–3 dos critérios de aceitação da tela de cadastro de produtos.
    /// Roda antes de qualquer gravação no MySQL; retorna a mensagem exata
    /// do critério (ou null quando o preenchimento está válido).
    /// </summary>
    protected override string? ValidarRegrasDeNegocio(
        IReadOnlyDictionary<string, object?> valores,
        out string? campoFoco)
    {
        var nome = valores.TryGetValue("nome", out var valorNome) ? valorNome as string : null;
        var preco = LerDecimal(valores, "preco_venda");
        var quantidade = LerDecimal(valores, "estoque");

        var erro = ValidacaoProduto.Validar(nome, preco, quantidade);
        campoFoco = erro switch
        {
            ValidacaoProduto.MsgNomeObrigatorio => "nome",
            ValidacaoProduto.MsgPrecoMaiorQueZero => "preco_venda",
            ValidacaoProduto.MsgQuantidadeNegativa => "estoque",
            _ => null
        };
        return erro;
    }

    private static decimal LerDecimal(IReadOnlyDictionary<string, object?> valores, string chave)
    {
        if (!valores.TryGetValue(chave, out var valor)) return 0m;
        return valor switch
        {
            decimal numero => numero,
            null or DBNull => 0m,
            _ => decimal.TryParse(valor.ToString(), out var convertido) ? convertido : 0m
        };
    }
}
