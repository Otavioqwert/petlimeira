using PetLimeira.Forms;
using PetLimeira.Services;

namespace PetLimeira.Forms.Cadastro;

public sealed class PetsForms : CrudForm
{
    public PetsForms() : base(new DefinicaoCrud("Cadastro de Pets", "pets", "id_pet", new[]
    {
        // ComboBox com os tutores cadastrados (tabela clientes): mostra o nome
        // do tutor na tela e grava o id_cliente no banco.
        new CampoCrud("id_cliente", "Tutor (cliente)", TipoCampo.SelecaoRegistro, true,
            TabelaOrigem: "clientes", ColunaId: "id_cliente", ColunaTexto: "nome"),
        new CampoCrud("nome", "Nome do pet", TipoCampo.Texto, true),
        new CampoCrud("especie", "Espécie", TipoCampo.Texto, true),
        new CampoCrud("raca", "Raça"),
        new CampoCrud("sexo", "Sexo"),
        new CampoCrud("data_nascimento", "Data de nascimento", TipoCampo.Data),
        new CampoCrud("peso", "Peso (kg)", TipoCampo.Decimal),
        new CampoCrud("cor", "Cor"),
        new CampoCrud("observacoes", "Observações", TipoCampo.TextoLongo)
    })) { }
}