namespace Laboratoire.Application.Utils;

public static class BrazilClock
{
    // O servidor pode estar em UTC, onde o dia vira três horas antes.
    private static readonly TimeSpan _offset = TimeSpan.FromHours(-3);

    public static DateTime Now => DateTime.SpecifyKind(DateTime.UtcNow.Add(_offset), DateTimeKind.Unspecified);
    public static DateTime Today => ToDate(DateTime.UtcNow);

    public static DateTime ToDate(DateTime utcNow) => utcNow.Add(_offset).Date;
}
