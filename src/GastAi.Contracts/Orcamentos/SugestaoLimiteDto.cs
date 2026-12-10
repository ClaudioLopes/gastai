namespace GastAi.Contracts.Orcamentos;

/// <summary>
/// Limite sugerido a partir do histórico recente. <see cref="CategoriaId"/> nulo é a sugestão do orçamento geral.
/// </summary>
public record SugestaoLimiteDto(
    int? CategoriaId,
    string CategoriaNome,
    decimal MediaMensal,
    decimal ValorSugerido,
    int MesesConsiderados);
