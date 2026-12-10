using System.Security.Cryptography;
using System.Text;
using GastAi.Application.Orcamentos;
using GastAi.Application.Relatorios;
using GastAi.Contracts.Insights;
using GastAi.Domain.Exceptions;

namespace GastAi.Application.Insights;

public class AnaliseFinanceiraService(
    IRelatorioMensalService relatorios,
    IEvolucaoService evolucoes,
    IOrcamentoService orcamentos,
    IGeradorDeTexto gerador,
    CacheDeAnalises cache,
    AnaliseFinanceiraOptions opcoes,
    TimeProvider relogio) : IAnaliseFinanceiraService
{
    private const int MesesDeEvolucao = 6;

    public const string InstrucaoDeSistema =
        "Você é um assistente de finanças pessoais que analisa os números de um mês para o próprio dono deles. " +
        "Responda em português do Brasil, em tom direto e amigável, em no máximo 180 palavras. " +
        "Use apenas os números fornecidos; não invente valores, categorias nem causas. " +
        "Estruture em 3 a 5 observações curtas, uma por linha, começando com \"- \". Cubra o que mais pesa nos gastos, " +
        "o que mais subiu ou caiu em relação ao mês anterior, o andamento dos orçamentos (se houver) e a tendência dos últimos meses. " +
        "Termine com uma linha \"Sugestão:\" com uma ação concreta e realista. " +
        "Não use markdown (sem asteriscos, sem negrito, sem títulos) e não repita todos os números recebidos.";

    public async Task<AnaliseFinanceiraDto> GerarAsync(int ano, int mes, CancellationToken ct = default)
    {
        if (mes is < 1 or > 12 || ano is < 2000 or > 2100)
            throw new DomainException("Mês inválido.");

        var relatorio = await relatorios.GerarAsync(ano, mes, ct);

        if (relatorio.TotalGastos == 0 && relatorio.TotalReceitas == 0)
            throw new DomainException("Não há lançamentos neste mês para analisar.");

        var evolucao = await evolucoes.GerarAsync(ano, mes, MesesDeEvolucao, ct);
        var orcamentosDoMes = await orcamentos.ListarAsync(ano, mes, ct);

        var resumo = ResumoFinanceiroBuilder.Montar(relatorio, evolucao, orcamentosDoMes, opcoes.IncluirDescricoes);

        var agora = relogio.GetUtcNow();
        var chave = ChaveDoCache(ano, mes, resumo);

        if (cache.TryGet(chave, agora, out var emCache))
            return emCache;

        var texto = await gerador.GerarAsync(InstrucaoDeSistema, resumo, ct);
        var analise = new AnaliseFinanceiraDto(texto.Trim(), agora);

        cache.Set(chave, analise, agora);
        return analise;
    }

    private static string ChaveDoCache(int ano, int mes, string resumo)
        => $"{ano}-{mes}-{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(resumo)))}";
}
