using System.Text;
using CsvProcessor.Domain.Interfaces;

namespace CsvProcessor.Infrastructure.Csv;

public class CsvWriter : ICsvWriter
{
    public Task<byte[]> WriteNamesAsync(IEnumerable<string> names, CancellationToken cancellationToken = default)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Nome");

        foreach (var name in names)
        {
            cancellationToken.ThrowIfCancellationRequested();
            sb.AppendLine(name);
        }

        return Task.FromResult(Encoding.UTF8.GetBytes(sb.ToString()));
    }
}
