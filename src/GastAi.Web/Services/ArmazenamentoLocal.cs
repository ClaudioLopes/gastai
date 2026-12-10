using System.Text.Json;
using Microsoft.JSInterop;

namespace GastAi.Web.Services;

/// <summary>Acesso ao localStorage do navegador; qualquer falha vira "sem dado" em vez de exceção.</summary>
public class ArmazenamentoLocal(IJSRuntime js)
{
    private static readonly JsonSerializerOptions OpcoesJson = new(JsonSerializerDefaults.Web);

    public async Task<string?> LerAsync(string chave)
    {
        try
        {
            return await js.InvokeAsync<string?>("gastaiArmazenamento.ler", chave);
        }
        catch (JSException)
        {
            return null;
        }
    }

    /// <summary>Retorna false quando o navegador não permitiu gravar (modo privado, dados do site bloqueados, cota cheia).</summary>
    public async Task<bool> GravarAsync(string chave, string valor)
    {
        try
        {
            return await js.InvokeAsync<bool>("gastaiArmazenamento.gravar", chave, valor);
        }
        catch (JSException)
        {
            return false;
        }
    }

    public async Task RemoverAsync(string chave)
    {
        try
        {
            await js.InvokeVoidAsync("gastaiArmazenamento.remover", chave);
        }
        catch (JSException)
        {
        }
    }

    public async Task<T?> LerJsonAsync<T>(string chave)
    {
        var texto = await LerAsync(chave);
        if (string.IsNullOrEmpty(texto))
            return default;

        try
        {
            return JsonSerializer.Deserialize<T>(texto, OpcoesJson);
        }
        catch (JsonException)
        {
            return default;
        }
    }

    public Task<bool> GravarJsonAsync<T>(string chave, T valor)
        => GravarAsync(chave, JsonSerializer.Serialize(valor, OpcoesJson));
}
