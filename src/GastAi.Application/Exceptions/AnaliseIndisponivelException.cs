namespace GastAi.Application.Exceptions;

/// <summary>
/// A análise com IA não pôde ser gerada agora por um motivo que não é culpa do pedido
/// (serviço não configurado, cota esgotada, provedor fora do ar). A mensagem é exibida ao usuário.
/// </summary>
public class AnaliseIndisponivelException(string message) : Exception(message);
