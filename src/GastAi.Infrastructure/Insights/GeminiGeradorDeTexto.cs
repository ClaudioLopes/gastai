using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using GastAi.Application.Exceptions;
using GastAi.Application.Insights;

namespace GastAi.Infrastructure.Insights;

/// <summary>Configuração do Gemini. A chave vem de um segredo (Gemini__ApiKey), nunca do repositório.</summary>
public class GeminiOptions
{
    public const string ModeloPadrao = "gemini-3.5-flash-lite";

    public string? ApiKey { get; set; }
    public string Modelo { get; set; } = ModeloPadrao;
    public string UrlBase { get; set; } = "https://generativelanguage.googleapis.com/v1beta";
}

/// <summary>
/// Chama a API REST do Gemini (generateContent). A chave vai no cabeçalho x-goog-api-key, e não na URL,
/// para não aparecer em logs de requisição.
/// </summary>
public class GeminiGeradorDeTexto(HttpClient http, GeminiOptions opcoes) : IGeradorDeTexto
{
    private const int LimiteDeTokensDaResposta = 2048;

    public async Task<string> GerarAsync(string instrucaoDeSistema, string conteudo, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(opcoes.ApiKey))
            throw new AnaliseIndisponivelException("A análise com IA ainda não foi configurada neste servidor.");

        var corpo = new
        {
            systemInstruction = new { parts = new[] { new { text = instrucaoDeSistema } } },
            contents = new[] { new { role = "user", parts = new[] { new { text = conteudo } } } },
            generationConfig = new { temperature = 0.4, maxOutputTokens = LimiteDeTokensDaResposta },
        };

        var url = $"{opcoes.UrlBase.TrimEnd('/')}/models/{Uri.EscapeDataString(opcoes.Modelo)}:generateContent";
        using var requisicao = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(corpo) };
        requisicao.Headers.Add("x-goog-api-key", opcoes.ApiKey);

        HttpResponseMessage resposta;
        try
        {
            resposta = await http.SendAsync(requisicao, ct);
        }
        catch (HttpRequestException)
        {
            throw new AnaliseIndisponivelException("Não consegui falar com a IA agora. Tente de novo em instantes.");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new AnaliseIndisponivelException("A IA demorou demais para responder. Tente de novo em instantes.");
        }

        using (resposta)
        {
            if (!resposta.IsSuccessStatusCode)
                throw ErroDaApi(resposta.StatusCode);

            var dados = await resposta.Content.ReadFromJsonAsync<RespostaGemini>(ct);
            return ExtrairTexto(dados);
        }
    }

    private static AnaliseIndisponivelException ErroDaApi(HttpStatusCode status) => status switch
    {
        HttpStatusCode.TooManyRequests =>
            new("O limite gratuito da IA foi atingido por agora. Tente de novo mais tarde.") ,
        HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound =>
            new("A IA recusou o pedido (chave ou modelo inválido). Verifique a configuração do servidor."),
        _ => new("A IA está fora do ar agora. Tente de novo em instantes."),
    };

    private static string ExtrairTexto(RespostaGemini? dados)
    {
        var partes = dados?.Candidates?.FirstOrDefault()?.Content?.Parts;
        var texto = new StringBuilder();

        if (partes is not null)
        {
            foreach (var parte in partes)
            {
                if (parte.Thought != true && !string.IsNullOrWhiteSpace(parte.Text))
                    texto.Append(parte.Text);
            }
        }

        if (texto.Length == 0)
            throw new AnaliseIndisponivelException("A IA não devolveu uma análise para este mês. Tente de novo.");

        return texto.ToString();
    }

    private sealed class RespostaGemini
    {
        [JsonPropertyName("candidates")] public List<Candidato>? Candidates { get; set; }
    }

    private sealed class Candidato
    {
        [JsonPropertyName("content")] public Conteudo? Content { get; set; }
    }

    private sealed class Conteudo
    {
        [JsonPropertyName("parts")] public List<Parte>? Parts { get; set; }
    }

    private sealed class Parte
    {
        [JsonPropertyName("text")] public string? Text { get; set; }
        [JsonPropertyName("thought")] public bool? Thought { get; set; }
    }
}
