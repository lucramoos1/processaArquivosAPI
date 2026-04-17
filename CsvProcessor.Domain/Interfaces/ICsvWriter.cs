namespace CsvProcessor.Domain.Interfaces;

public interface ICsvWriter
{
    Task<byte[]> WriteNamesAsync(IEnumerable<string> names, CancellationToken cancellationToken = default);
}
