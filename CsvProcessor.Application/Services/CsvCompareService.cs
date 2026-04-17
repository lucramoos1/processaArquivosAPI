using CsvProcessor.Domain.Interfaces;

namespace CsvProcessor.Application.Services;

public record CompareResult(byte[] Arquivo, List<string> NovosNomes);

public class CsvCompareService
{
    private readonly ICsvReader _csvReader;
    private readonly ICsvWriter _csvWriter;

    public CsvCompareService(ICsvReader csvReader, ICsvWriter csvWriter)
    {
        _csvReader = csvReader;
        _csvWriter = csvWriter;
    }

    public async Task<CompareResult> CompareAndGenerateAsync(Stream planilhaAtual, Stream planilhaAntiga, CancellationToken cancellationToken = default)
    {
        var task1 = _csvReader.ReadNamesAsync(planilhaAtual, cancellationToken);
        var task2 = _csvReader.ReadNamesAsync(planilhaAntiga, cancellationToken);

        await Task.WhenAll(task1, task2);

        var nomesAtuais = task1.Result;
        var nomesAntigos = task2.Result;

        var novosNomes = nomesAtuais.Where(n => !nomesAntigos.Contains(n)).OrderBy(n => n).ToList();

        var listaFinal = nomesAntigos.OrderBy(n => n).Concat(novosNomes);

        var arquivo = await _csvWriter.WriteNamesAsync(listaFinal, cancellationToken);

        return new CompareResult(arquivo, novosNomes);
    }
}
