namespace PetLimeira.Models;
public sealed class Agendamento { public long Id { get; set; } public long IdPet { get; set; } public long IdCliente { get; set; } public DateTime DataHora { get; set; } public string Status { get; set; } = "Agendado"; public decimal Valor { get; set; } }
