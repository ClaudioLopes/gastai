using System.Net;
using System.Net.Http.Json;
using ClosedXML.Excel;
using GastAi.Contracts.Lancamentos;
using GastAi.Contracts.Relatorios;
using GastAi.Domain.Enums;

namespace GastAi.Api.Tests;

public class RelatorioExportacaoTests(GastAiApiFactory factory)
    : AuthenticatedApiTestBase(factory), IClassFixture<GastAiApiFactory>
{
    private const int CategoriaAlimentacaoId = 1;
    private const int CategoriaSalarioId = 7;

    private readonly GastAiApiFactory _factory = factory;

    [Fact]
    public async Task ExportarMensal_GeraPlanilhaComResumoCategoriasELancamentos()
    {
        await Client.PostAsJsonAsync("/api/lancamentos/gastos",
            new CriarGastoRequest(100m, new DateOnly(2036, 1, 10), "Mercado antigo", CategoriaAlimentacaoId, FormaPagamento.Pix, null));
        await Client.PostAsJsonAsync("/api/lancamentos/gastos",
            new CriarGastoRequest(150m, new DateOnly(2036, 2, 10), "Mercado", CategoriaAlimentacaoId, FormaPagamento.Credito, null));
        await Client.PostAsJsonAsync("/api/lancamentos/receitas",
            new CriarReceitaRequest(1000m, new DateOnly(2036, 2, 1), "Salário", CategoriaSalarioId, null));

        var response = await Client.GetAsync("/api/relatorios/mensal/exportar?ano=2036&mes=2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("GastAi-2036-02.xlsx", response.Content.Headers.ContentDisposition?.FileName?.Trim('"'));

        using var workbook = new XLWorkbook(await response.Content.ReadAsStreamAsync());
        Assert.Equal(["Resumo", "Por categoria", "Lançamentos"], workbook.Worksheets.Select(w => w.Name));

        var resumo = workbook.Worksheet("Resumo");
        Assert.Contains("fevereiro de 2036", resumo.Cell(1, 1).GetString());
        Assert.Equal(1000m, resumo.Cell(3, 2).GetValue<decimal>()); // Receitas
        Assert.Equal(150m, resumo.Cell(4, 2).GetValue<decimal>()); // Gastos
        Assert.Equal(850m, resumo.Cell(5, 2).GetValue<decimal>()); // Saldo

        var categorias = workbook.Worksheet("Por categoria");
        Assert.Equal("Alimentação", categorias.Cell(2, 1).GetString());
        Assert.Equal(150m, categorias.Cell(2, 2).GetValue<decimal>());
        Assert.Equal(100m, categorias.Cell(2, 4).GetValue<decimal>()); // mês anterior
        Assert.Equal(0.5m, categorias.Cell(2, 5).GetValue<decimal>()); // +50%

        var lancamentos = workbook.Worksheet("Lançamentos");
        Assert.Equal("Receita", lancamentos.Cell(2, 2).GetString());
        Assert.Equal(1000m, lancamentos.Cell(2, 7).GetValue<decimal>());
        Assert.Equal("Gasto", lancamentos.Cell(3, 2).GetString());
        Assert.Equal("Mercado", lancamentos.Cell(3, 4).GetString());
        Assert.Equal("Credito", lancamentos.Cell(3, 5).GetString());
        Assert.Equal(-150m, lancamentos.Cell(3, 7).GetValue<decimal>());
    }

    [Fact]
    public async Task ExportarMensal_MesSemLancamentos_GeraPlanilhaValida()
    {
        var response = await Client.GetAsync("/api/relatorios/mensal/exportar?ano=2037&mes=5");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var workbook = new XLWorkbook(await response.Content.ReadAsStreamAsync());
        Assert.Equal(3, workbook.Worksheets.Count);
    }

    [Fact]
    public async Task ExportarMensal_SemLogin_RetornaUnauthorized()
    {
        var response = await _factory.CreateClient().GetAsync("/api/relatorios/mensal/exportar?ano=2036&mes=2");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
