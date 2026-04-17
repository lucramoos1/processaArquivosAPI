using CsvProcessor.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace CsvProcessor.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CsvController : ControllerBase
{
    private readonly CsvCompareService _compareService;

    public CsvController(CsvCompareService compareService)
    {
        _compareService = compareService;
    }

    /// <summary>
    /// Envia a planilha atual (file1) e a cópia antiga (file2).
    /// Retorna a planilha atualizada com os novos nomes adicionados.
    /// </summary>
    [HttpPost("compare")]
    [RequestSizeLimit(50 * 1024 * 1024)]
    public async Task<IActionResult> Compare(
        IFormFile planilhaAtual,
        IFormFile planilhaAntiga,
        CancellationToken cancellationToken)
    {
        if (planilhaAtual is null || planilhaAntiga is null)
            return BadRequest("É necessário enviar a planilha atual e a planilha antiga.");

        if (!planilhaAtual.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ||
            !planilhaAntiga.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Ambos os arquivos devem ter extensão .csv.");

        await using var stream1 = planilhaAtual.OpenReadStream();
        await using var stream2 = planilhaAntiga.OpenReadStream();

        var result = await _compareService.CompareAndGenerateAsync(stream1, stream2, cancellationToken);

        Response.Headers.Append("X-Novos-Nomes", string.Join(", ", result.NovosNomes));
        Response.Headers.Append("X-Total-Novos", result.NovosNomes.Count.ToString());

        return File(result.Arquivo, "text/csv", "planilha_atualizada.csv");
    }
}
