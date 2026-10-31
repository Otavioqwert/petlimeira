using PetLimeira.Forms;
using PetLimeira.Services;

namespace PetLimeira.Forms.Agendamento;

public sealed class FuncionariosForm : CrudForm
{
    public FuncionariosForm() : base(new DefinicaoCrud("Funcionários", "funcionarios", "id_funcionario", new[]
    {
        new CampoCrud("nome", "Nome completo", TipoCampo.Texto, true),
        new CampoCrud("cpf", "CPF"),
        new CampoCrud("cargo", "Cargo"),
        new CampoCrud("telefone", "Telefone"),
        new CampoCrud("email", "E-mail")
    })) { }
}
