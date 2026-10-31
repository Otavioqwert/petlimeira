using PetLimeira.Forms;
using PetLimeira.Services;

namespace PetLimeira.Forms.Cadastro;

public sealed class FornecedoresForm : CrudForm
{
    public FornecedoresForm() : base(new DefinicaoCrud("Cadastro de Fornecedores", "fornecedores", "id_fornecedor", new[]
    {
        new CampoCrud("razao_social", "Razão social", TipoCampo.Texto, true),
        new CampoCrud("nome_fantasia", "Nome fantasia"),
        new CampoCrud("cnpj", "CNPJ"),
        new CampoCrud("telefone", "Telefone"),
        new CampoCrud("email", "E-mail"),
        new CampoCrud("endereco", "Endereço"),
        new CampoCrud("contato", "Pessoa de contato")
    })) { }
}