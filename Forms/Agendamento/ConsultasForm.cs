using PetLimeira.Forms;
using PetLimeira.Services;

namespace PetLimeira.Forms.Agendamento;

public sealed class ConsultasForm : CrudForm
{
    public ConsultasForm() : base(new DefinicaoCrud("Consultas / Agendamentos", "agendamentos", "id_agendamento", new[]
    {
        // Tutores cadastrados (tabela clientes): mostra o nome, grava o id_cliente.
        new CampoCrud("id_cliente", "Cliente (tutor)", TipoCampo.SelecaoRegistro, true,
            TabelaOrigem: "clientes", ColunaId: "id_cliente", ColunaTexto: "nome"),

        // Pets cadastrados (tabela pets), FILTRADOS pelo cliente selecionado acima.
        new CampoCrud("id_pet", "Pet", TipoCampo.SelecaoRegistro, true,
            TabelaOrigem: "pets", ColunaId: "id_pet", ColunaTexto: "nome",
            FiltroColuna: "id_cliente", FiltroDependeDe: "id_cliente"),

        // Serviços cadastrados (tabela servicos). Ao escolher, copia
        // servicos.preco para o campo "valor" deste form.
        new CampoCrud("id_servico", "Serviço", TipoCampo.SelecaoRegistro,
            TabelaOrigem: "servicos", ColunaId: "id_servico", ColunaTexto: "nome",
            PreencherCampo: "valor", PreencherColuna: "preco"),

        // Funcionários cadastrados (tabela funcionarios).
        new CampoCrud("id_funcionario", "Funcionário", TipoCampo.SelecaoRegistro,
            TabelaOrigem: "funcionarios", ColunaId: "id_funcionario", ColunaTexto: "nome"),

        new CampoCrud("data_hora", "Data e hora", TipoCampo.DataHora, true),
        new CampoCrud("status", "Status", TipoCampo.Selecao, true, 2,
            new[] { "Agendado", "Confirmado", "Em atendimento", "Concluído", "Cancelado", "Não compareceu" }),
        new CampoCrud("valor", "Valor", TipoCampo.Decimal, true),
        new CampoCrud("observacoes", "Observações", TipoCampo.TextoLongo)
    }, false)) { }
}