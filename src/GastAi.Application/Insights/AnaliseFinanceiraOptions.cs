namespace GastAi.Application.Insights;

public class AnaliseFinanceiraOptions
{
    /// <summary>
    /// Quando verdadeiro, o texto enviado à IA inclui as descrições dos gastos que mais mudaram
    /// (ex.: "Mercado"). Desligado por padrão: no plano gratuito do Gemini o Google pode usar o conteúdo
    /// enviado para melhorar seus produtos, então por padrão só saem totais por categoria.
    /// </summary>
    public bool IncluirDescricoes { get; set; }
}
