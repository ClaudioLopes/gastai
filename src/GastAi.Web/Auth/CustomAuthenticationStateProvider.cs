using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using GastAi.Contracts.Auth;
using GastAi.Web.Services;
using Microsoft.AspNetCore.Components.Authorization;

namespace GastAi.Web.Auth;

public class CustomAuthenticationStateProvider(HttpClient http, ArmazenamentoLocal armazenamento) : AuthenticationStateProvider
{
    private static readonly ClaimsPrincipal Anonimo = new(new ClaimsIdentity());

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        try
        {
            var response = await http.GetAsync("api/auth/me");

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                await armazenamento.RemoverAsync(ApiClient.ChaveUsuarioConhecido);
                return new AuthenticationState(Anonimo);
            }

            // Servidor com problema (5xx etc.) não é "deslogado": trata como sem conexão.
            if (!response.IsSuccessStatusCode)
                return await UsuarioConhecidoAsync();

            var me = await response.Content.ReadFromJsonAsync<MeResponse>();
            if (me is null)
                return new AuthenticationState(Anonimo);

            await armazenamento.GravarAsync(ApiClient.ChaveUsuarioConhecido, me.Email);
            return new AuthenticationState(Autenticado(me.Email));
        }
        catch (SemConexaoException)
        {
            return await UsuarioConhecidoAsync();
        }
    }

    /// <summary>
    /// Sem como confirmar a sessão no servidor, quem já entrou neste aparelho continua dentro, para
    /// lançar offline. Não abre nenhum dado: a API continua exigindo o login de verdade em cada requisição.
    /// </summary>
    private async Task<AuthenticationState> UsuarioConhecidoAsync()
    {
        var email = await armazenamento.LerAsync(ApiClient.ChaveUsuarioConhecido);
        return new AuthenticationState(string.IsNullOrEmpty(email) ? Anonimo : Autenticado(email));
    }

    public void NotificarMudancaDeEstado() => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());

    private static ClaimsPrincipal Autenticado(string email)
        => new(new ClaimsIdentity([new Claim(ClaimTypes.Name, email)], authenticationType: "cookie"));
}
