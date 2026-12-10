using GastAi.Application.Insights;
using GastAi.Contracts.Insights;
using Microsoft.AspNetCore.Mvc;

namespace GastAi.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InsightsController(IAnaliseFinanceiraService analiseService) : ControllerBase
{
    /// <summary>POST porque gera uma chamada à IA (consome cota); repetir sem mudar os números devolve o resultado em cache.</summary>
    [HttpPost("analise")]
    public async Task<ActionResult<AnaliseFinanceiraDto>> Analisar(
        [FromQuery] int ano, [FromQuery] int mes, CancellationToken ct)
        => Ok(await analiseService.GerarAsync(ano, mes, ct));
}
