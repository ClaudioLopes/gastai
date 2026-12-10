using System.Net.Http.Json;
using GastAi.Contracts.Auth;
using GastAi.Contracts.Categorias;
using GastAi.Contracts.Insights;
using GastAi.Contracts.Lancamentos;
using GastAi.Contracts.Orcamentos;
using GastAi.Contracts.Relatorios;
using GastAi.Domain.Enums;

namespace GastAi.Web.Services;

file record ProblemDetailsLike(string? Title, int? Status);

public class ApiClient(HttpClient http, ArmazenamentoLocal armazenamento)
{
    public Task LoginAsync(string email, string password)
        => SendJsonAsync(HttpMethod.Post, "api/auth/login", new LoginRequest(email, password));

    public async Task LogoutAsync()
    {
        await SendAsync(HttpMethod.Post, "api/auth/logout");
        await armazenamento.RemoverAsync(ChaveUsuarioConhecido);
    }

    /// <summary>
    /// Categorias de uma lista fechada (só ativas, por tipo) ficam em cache no aparelho: sem internet,
    /// é com elas que a tela de lançamento ainda consegue montar o formulário.
    /// </summary>
    public async Task<List<CategoriaDto>> GetCategoriasAsync(TipoLancamento? tipo = null, bool incluirInativas = false)
    {
        var query = new List<string>();
        if (tipo is not null) query.Add($"tipo={tipo}");
        if (incluirInativas) query.Add("incluirInativas=true");
        var queryString = query.Count > 0 ? "?" + string.Join("&", query) : string.Empty;

        var chaveCache = $"cache-categorias-{tipo?.ToString() ?? "todas"}";

        try
        {
            var categorias = await http.GetFromJsonAsync<List<CategoriaDto>>($"api/categorias{queryString}") ?? [];

            if (!incluirInativas)
                await armazenamento.GravarJsonAsync(chaveCache, categorias);

            return categorias;
        }
        catch (SemConexaoException) when (!incluirInativas)
        {
            var emCache = await armazenamento.LerJsonAsync<List<CategoriaDto>>(chaveCache);
            if (emCache is null)
                throw;

            return emCache;
        }
    }

    /// <summary>Chave do localStorage com o e-mail do último login, usada para abrir o app offline.</summary>
    public const string ChaveUsuarioConhecido = "usuario-conhecido";

    public Task<CategoriaDto?> CriarCategoriaAsync(CriarCategoriaRequest request)
        => PostAsync<CriarCategoriaRequest, CategoriaDto>("api/categorias", request);

    public Task DesativarCategoriaAsync(int id)
        => SendAsync(HttpMethod.Post, $"api/categorias/{id}/desativar");

    public async Task<List<LancamentoDto>> GetLancamentosAsync(int ano, int mes)
        => await http.GetFromJsonAsync<List<LancamentoDto>>($"api/lancamentos?ano={ano}&mes={mes}") ?? [];

    public Task<RegistrarGastoResultDto?> RegistrarGastoAsync(CriarGastoRequest request)
        => PostAsync<CriarGastoRequest, RegistrarGastoResultDto>("api/lancamentos/gastos", request);

    public Task<LancamentoDto?> RegistrarReceitaAsync(CriarReceitaRequest request)
        => PostAsync<CriarReceitaRequest, LancamentoDto>("api/lancamentos/receitas", request);

    public async Task<List<LancamentoDto>> GetLancamentosAConfirmarAsync()
        => await http.GetFromJsonAsync<List<LancamentoDto>>("api/lancamentos/a-confirmar") ?? [];

    public Task<LancamentoDto?> ConfirmarLancamentoAsync(int id)
        => PostAsync<object, LancamentoDto>($"api/lancamentos/{id}/confirmar", new { });

    public Task<LancamentoDto?> AtualizarLancamentoAsync(int id, AtualizarLancamentoRequest request)
        => PutAsync<AtualizarLancamentoRequest, LancamentoDto>($"api/lancamentos/{id}", request);

    public Task ExcluirLancamentoAsync(int id)
        => SendAsync(HttpMethod.Delete, $"api/lancamentos/{id}");

    public async Task<RelatorioMensalDto?> GetRelatorioMensalAsync(int ano, int mes)
        => await http.GetFromJsonAsync<RelatorioMensalDto>($"api/relatorios/mensal?ano={ano}&mes={mes}");

    public async Task<List<GastoRecorrenteDto>> GetGastosRecorrentesAsync(int ano, int mes)
        => await http.GetFromJsonAsync<List<GastoRecorrenteDto>>($"api/relatorios/recorrentes?ano={ano}&mes={mes}") ?? [];

    public async Task<List<EvolucaoMensalDto>> GetEvolucaoAsync(int ano, int mes, int meses)
        => await http.GetFromJsonAsync<List<EvolucaoMensalDto>>($"api/relatorios/evolucao?ano={ano}&mes={mes}&meses={meses}") ?? [];

    public async Task<AnaliseFinanceiraDto?> GerarAnaliseAsync(int ano, int mes)
    {
        var response = await http.PostAsync($"api/insights/analise?ano={ano}&mes={mes}", content: null);
        await ThrowIfFailedAsync(response);
        return await response.Content.ReadFromJsonAsync<AnaliseFinanceiraDto>();
    }

    public async Task<List<SugestaoLimiteDto>> GetSugestoesLimiteAsync(int ano, int mes)
        => await http.GetFromJsonAsync<List<SugestaoLimiteDto>>($"api/orcamentos/sugestoes?ano={ano}&mes={mes}") ?? [];

    public async Task<List<OrcamentoMensalDto>> GetOrcamentosAsync(int ano, int mes)
        => await http.GetFromJsonAsync<List<OrcamentoMensalDto>>($"api/orcamentos?ano={ano}&mes={mes}") ?? [];

    public Task<OrcamentoMensalDto?> DefinirOrcamentoAsync(DefinirOrcamentoRequest request)
        => PutAsync<DefinirOrcamentoRequest, OrcamentoMensalDto>("api/orcamentos", request);

    public Task ExcluirOrcamentoAsync(int id)
        => SendAsync(HttpMethod.Delete, $"api/orcamentos/{id}");

    private async Task<TResponse?> PostAsync<TRequest, TResponse>(string url, TRequest request)
    {
        var response = await http.PostAsJsonAsync(url, request);
        await ThrowIfFailedAsync(response);
        return await response.Content.ReadFromJsonAsync<TResponse>();
    }

    private async Task<TResponse?> PutAsync<TRequest, TResponse>(string url, TRequest request)
    {
        var response = await http.PutAsJsonAsync(url, request);
        await ThrowIfFailedAsync(response);
        return await response.Content.ReadFromJsonAsync<TResponse>();
    }

    private async Task SendAsync(HttpMethod method, string url)
    {
        var response = await http.SendAsync(new HttpRequestMessage(method, url));
        await ThrowIfFailedAsync(response);
    }

    private async Task SendJsonAsync<TRequest>(HttpMethod method, string url, TRequest body)
    {
        var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(body) };
        var response = await http.SendAsync(request);
        await ThrowIfFailedAsync(response);
    }

    private static async Task ThrowIfFailedAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return;

        ProblemDetailsLike? problem = null;
        try
        {
            problem = await response.Content.ReadFromJsonAsync<ProblemDetailsLike>();
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or NotSupportedException)
        {
            // erro sem corpo JSON (ex.: 401 vazio): cai na mensagem genérica abaixo.
        }

        throw new ApiException(problem?.Title ?? $"Erro inesperado ({(int)response.StatusCode}).", (int)response.StatusCode);
    }
}
