using GastAi.Application.Lancamentos;
using GastAi.Application.Relatorios;
using GastAi.Contracts.Relatorios;
using Microsoft.AspNetCore.Mvc;

namespace GastAi.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RelatoriosController(
    IRelatorioMensalService relatorioMensalService,
    IGastosRecorrentesService gastosRecorrentesService,
    IEvolucaoService evolucaoService,
    ILancamentoService lancamentoService,
    IRelatorioExcelExporter excelExporter) : ControllerBase
{
    private const string TipoXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet("mensal/exportar")]
    public async Task<IActionResult> ExportarMensal(
        [FromQuery] int ano, [FromQuery] int mes, CancellationToken ct)
    {
        var relatorio = await relatorioMensalService.GerarAsync(ano, mes, ct);
        var lancamentos = await lancamentoService.ListarPorMesAsync(ano, mes, ct);

        var arquivo = excelExporter.Gerar(relatorio, lancamentos);
        return File(arquivo, TipoXlsx, $"GastAi-{ano:0000}-{mes:00}.xlsx");
    }

    [HttpGet("evolucao")]
    public async Task<ActionResult<IReadOnlyList<EvolucaoMensalDto>>> Evolucao(
        [FromQuery] int ano, [FromQuery] int mes, [FromQuery] int meses = 6, CancellationToken ct = default)
        => Ok(await evolucaoService.GerarAsync(ano, mes, meses, ct));

    [HttpGet("recorrentes")]
    public async Task<ActionResult<IReadOnlyList<GastoRecorrenteDto>>> Recorrentes(
        [FromQuery] int ano, [FromQuery] int mes, [FromQuery] int meses = 6, CancellationToken ct = default)
        => Ok(await gastosRecorrentesService.ListarAsync(ano, mes, meses, ct));

    [HttpGet("mensal")]
    public async Task<ActionResult<RelatorioMensalDto>> Mensal(
        [FromQuery] int ano, [FromQuery] int mes, CancellationToken ct)
        => Ok(await relatorioMensalService.GerarAsync(ano, mes, ct));
}
