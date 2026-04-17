using System.Text;
using CsvProcessor.Domain.Interfaces;

namespace CsvProcessor.Infrastructure.Csv;

public class CsvReader : ICsvReader
{
    public async Task<HashSet<string>> ReadNamesAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);

        var headerLine = await reader.ReadLineAsync(cancellationToken);
        if (headerLine is null)
            return names;

        var headers = headerLine.Split(',', StringSplitOptions.TrimEntries);
        var nameIndex = Array.FindIndex(headers, h => h.Equals("Nome", StringComparison.OrdinalIgnoreCase)
                                                      || h.Equals("Name", StringComparison.OrdinalIgnoreCase));
        if (nameIndex < 0)
            nameIndex = 0;

        while (!cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (line is null)
                break;

            if (string.IsNullOrWhiteSpace(line))
                continue;

            var columns = line.Split(',', StringSplitOptions.TrimEntries);
            if (columns.Length > nameIndex)
            {
                var name = columns[nameIndex];
                if (!string.IsNullOrWhiteSpace(name))
                    names.Add(name);
            }
        }

        return names;
    }
}
