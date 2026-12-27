namespace Laboratoire.Domain.Entity;

/// <summary>
/// What changed in a report after it was issued.
/// </summary>
public class Rectification
{
    public DateTime Date { get; set; }
    // Nulo quando a mudança foi feita fora do sistema.
    public string? UserName { get; set; }
    public RectificationChange[] Changes { get; set; } = [];
}

public class RectificationChange
{
    public string? Field { get; set; }
    public string? Before { get; set; }
    public string? After { get; set; }
    // O PDF é público: nele, um dado pessoal corrigido aparece só pelo nome do campo.
    public bool IsPersonal { get; set; }

    public string ToPublicText()
    => IsPersonal ? $"{Field} (cadastro corrigido)" : $"{Field}: de {Before ?? "vazio"} para {After ?? "vazio"}";
}
