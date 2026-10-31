namespace PetLimeira.Models;

public sealed class Usuario
{
    public long id_usuario { get; set; }
    public string usuario { get; set; } = "";
    public string Senha { get; set; } = "";
    public bool Ativo { get; set; } = true;
}