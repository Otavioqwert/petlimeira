namespace PetLimeira.Models;
public sealed class Pet { public long Id { get; set; } public long IdCliente { get; set; } public string Nome { get; set; } = ""; public string Especie { get; set; } = ""; public string? Raca { get; set; } public DateTime? DataNascimento { get; set; } }
