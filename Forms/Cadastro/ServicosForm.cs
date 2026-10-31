using PetLimeira.Forms;
using PetLimeira.Services;

namespace PetLimeira.Forms.Cadastro;

public sealed class ServicosForm : CrudForm
{
    public ServicosForm() : base(new DefinicaoCrud("Cadastro de Serviços", "servicos", "id_servico", new[]
    {
        new CampoCrud("nome", "Nome do serviço", TipoCampo.Texto, true),
        new CampoCrud("descricao", "Descrição", TipoCampo.TextoLongo),
        new CampoCrud("duracao_minutos", "Duração (minutos)", TipoCampo.Numero),
        new CampoCrud("preco", "Preço", TipoCampo.Decimal, true)
    })) { }
}
