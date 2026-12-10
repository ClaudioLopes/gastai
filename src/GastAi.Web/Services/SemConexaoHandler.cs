namespace GastAi.Web.Services;

/// <summary>
/// Converte a falha de rede do navegador (HttpRequestException) em <see cref="SemConexaoException"/>,
/// para o resto do app tratar "sem conexão" como um erro de API comum, sem derrubar a página.
/// </summary>
public class SemConexaoHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            return await base.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new SemConexaoException(ex);
        }
    }
}
