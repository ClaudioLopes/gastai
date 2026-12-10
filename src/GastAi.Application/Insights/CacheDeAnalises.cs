using System.Collections.Concurrent;
using GastAi.Contracts.Insights;

namespace GastAi.Application.Insights;

/// <summary>
/// Guarda por um tempo a análise já gerada para os mesmos números. Clicar de novo sem nada ter mudado
/// não gasta a cota gratuita da IA. Singleton em memória: reiniciar o servidor apenas limpa o cache.
/// </summary>
public class CacheDeAnalises
{
    private const int MaximoDeItens = 50;
    private static readonly TimeSpan Validade = TimeSpan.FromMinutes(30);

    private readonly ConcurrentDictionary<string, AnaliseFinanceiraDto> _itens = new();

    public bool TryGet(string chave, DateTimeOffset agora, out AnaliseFinanceiraDto analise)
    {
        if (_itens.TryGetValue(chave, out var guardada) && agora - guardada.GeradaEm < Validade)
        {
            analise = guardada;
            return true;
        }

        analise = null!;
        return false;
    }

    public void Set(string chave, AnaliseFinanceiraDto analise, DateTimeOffset agora)
    {
        if (_itens.Count >= MaximoDeItens)
        {
            foreach (var vencida in _itens.Where(i => agora - i.Value.GeradaEm >= Validade).Select(i => i.Key).ToList())
                _itens.TryRemove(vencida, out _);

            if (_itens.Count >= MaximoDeItens)
                _itens.Clear();
        }

        _itens[chave] = analise;
    }
}
