namespace TeachBack.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}