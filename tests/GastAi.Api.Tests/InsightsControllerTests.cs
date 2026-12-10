using System.Net;
using System.Net.Http.Json;
using GastAi.Application.Insights;
using GastAi.Contracts.Insights;
using GastAi.Contracts.Lancamentos;
using GastAi.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GastAi.Api.Tests;

public class InsightsControllerTests(GastAiApiFactory factory)
    : AuthenticatedApiTestBase(factory), IClassFixture<GastAiApiFactory>
{
    private const int CategoriaAlimentacaoId = 1;

    private sealed class GeradorFalso : IGeradorDeTexto
    {
        public string? UltimoConteudo { get; private set; }

        public Task<string> GerarAsync(string instrucaoDeSistema, string conteudo, CancellationToken ct = default)
        {
            UltimoConteudo = conteudo;
            return Task.FromResult("- Análise de teste.");
        }
    }

    private Task LancarGastoAsync(int ano, int mes)
        => Client.PostAsJsonAsync("/api/lancamentos/gastos",
            new CriarGastoRequest(80m, new DateOnly(ano, mes, 5), "Mercado do Zé", CategoriaAlimentacaoId, FormaPagamento.Pix, null));

    [Fact]
    public async Task Analisar_SemSessao_Retorna401()
    {
        var anonimo = factory.CreateClient();

        var response = await anonimo.PostAsync("/api/insights/analise?ano=2037&mes=1", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Analisar_MesSemLancamentos_Retorna400()
    {
        var response = await Client.PostAsync("/api/insights/analise?ano=2037&mes=3", content: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problema = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("Não há lançamentos", problema!.Title);
    }

    [Fact]
    public async Task Analisar_IANaoConfigurada_Retorna503ComMensagem()
    {
        await LancarGastoAsync(2037, 2);

        var response = await Client.PostAsync("/api/insights/analise?ano=2037&mes=2", content: null);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var problema = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("não foi configurada", problema!.Title);
    }

    [Fact]
    public async Task Analisar_ComIA_DevolveTextoENaoMandaDescricaoPorPadrao()
    {
        var gerador = new GeradorFalso();
        using var comIA = factory.WithWebHostBuilder(b => b.ConfigureServices(s =>
        {
            s.RemoveAll<IGeradorDeTexto>();
            s.AddSingleton<IGeradorDeTexto>(gerador);
        }));
        var cliente = comIA.CreateClient();
        await cliente.PostAsJsonAsync("/api/auth/login",
            new GastAi.Contracts.Auth.LoginRequest(GastAiApiFactory.OwnerEmail, GastAiApiFactory.OwnerPassword));
        await cliente.PostAsJsonAsync("/api/lancamentos/gastos",
            new CriarGastoRequest(80m, new DateOnly(2037, 4, 5), "Mercado do Zé", CategoriaAlimentacaoId, FormaPagamento.Pix, null));

        var response = await cliente.PostAsync("/api/insights/analise?ano=2037&mes=4", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var analise = await response.Content.ReadFromJsonAsync<AnaliseFinanceiraDto>();
        Assert.Equal("- Análise de teste.", analise!.Texto);
        Assert.Contains("Alimentação", gerador.UltimoConteudo);
        Assert.DoesNotContain("Mercado do Zé", gerador.UltimoConteudo);
    }
}
