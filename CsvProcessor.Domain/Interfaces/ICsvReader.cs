namespace CsvProcessor.Domain.Interfaces;

public interface ICsvReader
{
    Task<HashSet<string>> ReadNamesAsync(Stream stream, CancellationToken cancellationToken = default);
}
