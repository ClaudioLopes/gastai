using System.Net;
using System.Text;
using GastAi.Application.Exceptions;
using GastAi.Infrastructure.Insights;

namespace GastAi.Api.Tests;

public class GeminiGeradorDeTextoTests
{
    private sealed class ManipuladorFalso(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requisicoes { get; } = [];
        public List<string> Corpos { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requisicoes.Add(request);
            Corpos.Add(request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct));
            return responder(request);
        }
    }

    private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK)
        => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static GeminiGeradorDeTexto Criar(ManipuladorFalso manipulador, string? chave = "chave-secreta")
        => new(new HttpClient(manipulador), new GeminiOptions { ApiKey = chave });

    [Fact]
    public async Task GerarAsync_EnviaChaveNoCabecalho_NaoNaUrl_EDevolveOTexto()
    {
        var manipulador = new ManipuladorFalso(_ => Json(
            """{"candidates":[{"content":{"parts":[{"text":"- Primeira "},{"text":"observação."}]},"finishReason":"STOP"}]}"""));

        var texto = await Criar(manipulador).GerarAsync("seja breve", "gastos: 100");

        Assert.Equal("- Primeira observação.", texto);

        var requisicao = Assert.Single(manipulador.Requisicoes);
        Assert.Equal(HttpMethod.Post, requisicao.Method);
        Assert.Equal(
            "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent",
            requisicao.RequestUri!.ToString());
        Assert.DoesNotContain("chave-secreta", requisicao.RequestUri.ToString());
        Assert.Equal("chave-secreta", Assert.Single(requisicao.Headers.GetValues("x-goog-api-key")));

        var corpo = manipulador.Corpos[0];
        Assert.Contains("\"systemInstruction\"", corpo);
        Assert.Contains("seja breve", corpo);
        Assert.Contains("gastos: 100", corpo);
        Assert.Contains("\"maxOutputTokens\"", corpo);
    }

    [Fact]
    public async Task GerarAsync_IgnoraPartesDePensamento()
    {
        var manipulador = new ManipuladorFalso(_ => Json(
            """{"candidates":[{"content":{"parts":[{"text":"raciocínio interno","thought":true},{"text":"Resposta."}]}}]}"""));

        Assert.Equal("Resposta.", await Criar(manipulador).GerarAsync("s", "c"));
    }

    [Fact]
    public async Task GerarAsync_SemChave_FalhaSemFazerRequisicao()
    {
        var manipulador = new ManipuladorFalso(_ => Json("{}"));

        var ex = await Assert.ThrowsAsync<AnaliseIndisponivelException>(() => Criar(manipulador, chave: null).GerarAsync("s", "c"));

        Assert.Contains("não foi configurada", ex.Message);
        Assert.Empty(manipulador.Requisicoes);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "limite gratuito")]
    [InlineData(HttpStatusCode.Forbidden, "chave ou modelo inválido")]
    [InlineData(HttpStatusCode.BadRequest, "chave ou modelo inválido")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "fora do ar")]
    [InlineData(HttpStatusCode.InternalServerError, "fora do ar")]
    public async Task GerarAsync_ErroDaApi_VirouMensagemClaraSemVazarDetalhes(HttpStatusCode status, string trecho)
    {
        var manipulador = new ManipuladorFalso(_ => Json("""{"error":{"message":"detalhe interno chave-secreta"}}""", status));

        var ex = await Assert.ThrowsAsync<AnaliseIndisponivelException>(() => Criar(manipulador).GerarAsync("s", "c"));

        Assert.Contains(trecho, ex.Message);
        Assert.DoesNotContain("chave-secreta", ex.Message);
    }

    [Theory]
    [InlineData("""{"promptFeedback":{"blockReason":"SAFETY"}}""")]
    [InlineData("""{"candidates":[{"finishReason":"SAFETY"}]}""")]
    [InlineData("""{"candidates":[{"content":{"parts":[{"text":"   "}]}}]}""")]
    public async Task GerarAsync_RespostaSemTexto_FalhaComMensagemClara(string json)
    {
        var manipulador = new ManipuladorFalso(_ => Json(json));

        var ex = await Assert.ThrowsAsync<AnaliseIndisponivelException>(() => Criar(manipulador).GerarAsync("s", "c"));

        Assert.Contains("não devolveu uma análise", ex.Message);
    }

    [Fact]
    public async Task GerarAsync_FalhaDeRede_VirouMensagemClara()
    {
        var manipulador = new ManipuladorFalso(_ => throw new HttpRequestException("sem rede"));

        var ex = await Assert.ThrowsAsync<AnaliseIndisponivelException>(() => Criar(manipulador).GerarAsync("s", "c"));

        Assert.Contains("Não consegui falar com a IA", ex.Message);
    }
}
