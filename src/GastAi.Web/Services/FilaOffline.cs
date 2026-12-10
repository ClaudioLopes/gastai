using System.Text.Json;
using GastAi.Contracts.Lancamentos;

namespace GastAi.Web.Services;

public record ItemFilaOffline(Guid Id, string Tipo, string Json, string Resumo);

public record ResultadoSincronizacao(int Enviados, IReadOnlyList<string> Rejeitados, int Restantes);

/// <summary>
/// Lançamentos feitos sem conexão ficam guardados no aparelho (localStorage) e são enviados, em ordem,
/// quando a internet volta. Um item só sai da fila depois que o servidor confirmou ou o rejeitou de vez.
/// </summary>
public class FilaOffline(ArmazenamentoLocal armazenamento, ApiClient api)
{
    private const string Chave = "fila-offline";
    private const string TipoGasto = "gasto";
    private const string TipoReceita = "receita";

    private static readonly JsonSerializerOptions OpcoesJson = new(JsonSerializerDefaults.Web);

    private bool sincronizando;

    /// <summary>Disparado sempre que a fila muda (item entrou ou foi enviado), para a tela atualizar o aviso.</summary>
    public event Action? Alterada;

    /// <summary>Guarda o gasto para envio posterior. Retorna false se o navegador não permitiu guardar (o lançamento NÃO foi salvo).</summary>
    public Task<bool> EnfileirarGastoAsync(CriarGastoRequest request)
        => AdicionarAsync(new ItemFilaOffline(
            Guid.NewGuid(), TipoGasto, JsonSerializer.Serialize(request, OpcoesJson),
            $"Gasto de {Formatacao.Moeda(request.Valor)} em {request.Data:dd/MM}"));

    /// <inheritdoc cref="EnfileirarGastoAsync"/>
    public Task<bool> EnfileirarReceitaAsync(CriarReceitaRequest request)
        => AdicionarAsync(new ItemFilaOffline(
            Guid.NewGuid(), TipoReceita, JsonSerializer.Serialize(request, OpcoesJson),
            $"Receita de {Formatacao.Moeda(request.Valor)} em {request.Data:dd/MM}"));

    public async Task<int> ContarAsync() => (await LerAsync()).Count;

    /// <summary>
    /// Envia os itens pendentes. Para no primeiro que não puder ser enviado agora (sem conexão, sessão
    /// expirada ou erro do servidor) e o mantém na fila; descarta só os que o servidor recusou por dados inválidos.
    /// </summary>
    public async Task<ResultadoSincronizacao> SincronizarAsync()
    {
        if (sincronizando)
            return new ResultadoSincronizacao(0, [], await ContarAsync());

        sincronizando = true;
        var enviados = 0;
        var rejeitados = new List<string>();

        try
        {
            var itens = await LerAsync();

            while (itens.Count > 0)
            {
                var item = itens[0];

                try
                {
                    await EnviarAsync(item);
                    enviados++;
                }
                catch (ApiException ex) when (DeveManterNaFila(ex))
                {
                    break;
                }
                catch (ApiException ex)
                {
                    rejeitados.Add($"{item.Resumo}: {ex.Message}");
                }

                itens.RemoveAt(0);
                await GravarAsync(itens);
            }

            return new ResultadoSincronizacao(enviados, rejeitados, itens.Count);
        }
        finally
        {
            sincronizando = false;
            if (enviados > 0 || rejeitados.Count > 0)
                Alterada?.Invoke();
        }
    }

    /// <summary>Problemas passageiros (sem rede, não logado, servidor com erro, limite de requisições) não descartam o item.</summary>
    internal static bool DeveManterNaFila(ApiException ex)
        => ex is SemConexaoException
           || ex.StatusCode is null or 401 or 408 or 429 or >= 500;

    private async Task EnviarAsync(ItemFilaOffline item)
    {
        if (item.Tipo == TipoGasto)
            await api.RegistrarGastoAsync(JsonSerializer.Deserialize<CriarGastoRequest>(item.Json, OpcoesJson)!);
        else
            await api.RegistrarReceitaAsync(JsonSerializer.Deserialize<CriarReceitaRequest>(item.Json, OpcoesJson)!);
    }

    private async Task<bool> AdicionarAsync(ItemFilaOffline item)
    {
        var itens = await LerAsync();
        itens.Add(item);

        if (!await GravarAsync(itens))
            return false;

        Alterada?.Invoke();
        return true;
    }

    private async Task<List<ItemFilaOffline>> LerAsync()
        => await armazenamento.LerJsonAsync<List<ItemFilaOffline>>(Chave) ?? [];

    private async Task<bool> GravarAsync(List<ItemFilaOffline> itens)
    {
        if (itens.Count == 0)
        {
            await armazenamento.RemoverAsync(Chave);
            return true;
        }

        return await armazenamento.GravarJsonAsync(Chave, itens);
    }
}
