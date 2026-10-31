using PetLimeira.Forms;
using PetLimeira.Services;

namespace PetLimeira.Forms.Cadastro;

public sealed class ClientesForm : CrudForm
{
    public ClientesForm() : base(new DefinicaoCrud("Cadastro de Clientes", "clientes", "id_cliente", new[]
    {
        new CampoCrud("nome", "Nome completo", TipoCampo.Texto, true),
        new CampoCrud("cpf", "CPF"),
        new CampoCrud("telefone", "Telefone"),
        new CampoCrud("email", "E-mail"),
        new CampoCrud("endereco", "Endereço"),
        new CampoCrud("observacoes", "Observações", TipoCampo.TextoLongo)
    })) { }
}
