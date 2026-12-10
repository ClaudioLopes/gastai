namespace GastAi.Application.Insights;

/// <summary>Porta para um modelo de linguagem (hoje o Gemini). A implementação fica na Infrastructure.</summary>
public interface IGeradorDeTexto
{
    /// <exception cref="Exceptions.AnaliseIndisponivelException">Serviço não configurado, cota esgotada ou fora do ar.</exception>
    Task<string> GerarAsync(string instrucaoDeSistema, string conteudo, CancellationToken ct = default);
}
