namespace Laboratoire.Domain.Entity;

/// <summary>
/// A protocol accepts corrections in its own year and in the three years after it.
/// </summary>
public static class EditPeriod
{
    private const int Years = 3;

    public static int FirstYear(DateTime today) => today.Year - Years;

    // O ano é o do número do protocolo, como 0001/2026.
    public static bool IsClosed(string? protocolId, DateTime today)
    => int.TryParse(protocolId?.Split('/').Last(), out var year) && year < FirstYear(today);
}
