namespace GastAi.Web.Services;

public class ApiException(string message, int? statusCode = null) : Exception(message)
{
    /// <summary>Status HTTP da resposta de erro; nulo quando não houve resposta (ex.: sem conexão).</summary>
    public int? StatusCode { get; } = statusCode;
}

/// <summary>A requisição nem chegou ao servidor (sem internet, servidor fora do ar ou conexão interrompida).</summary>
public class SemConexaoException(Exception? causa = null)
    : ApiException("Sem conexão com a internet. Tente de novo quando voltar.")
{
    public Exception? Causa { get; } = causa;
}
