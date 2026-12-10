using System.Globalization;
using System.Text;
using GastAi.Contracts.Orcamentos;
using GastAi.Contracts.Relatorios;

namespace GastAi.Application.Insights;

/// <summary>
/// Monta o texto com os números do mês que é enviado à IA. Só sai daqui o que está neste texto:
/// totais, categorias, evolução e orçamentos — e, apenas se pedido, descrições dos gastos que mais mudaram.
/// </summary>
public static class ResumoFinanceiroBuilder
{
    private const int MaxDescricoesPorCategoria = 3;

    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public static string Montar(
        RelatorioMensalDto relatorio,
        IReadOnlyList<EvolucaoMensalDto> evolucao,
        IReadOnlyList<OrcamentoMensalDto> orcamentos,
        bool incluirDescricoes)
    {
        var texto = new StringBuilder();
        var comparacao = relatorio.ComparacaoMesAnterior;

        texto.AppendLine($"Mês analisado: {NomeMes(relatorio.Ano, relatorio.Mes)}");
        texto.AppendLine($"Receitas: {Moeda(relatorio.TotalReceitas)}");
        texto.AppendLine($"Gastos: {Moeda(relatorio.TotalGastos)}");
        texto.AppendLine($"Saldo: {Moeda(relatorio.Saldo)}");

        if (comparacao.ExisteDadosMesAnterior)
        {
            texto.AppendLine(
                $"Mês anterior: gastos {Moeda(comparacao.TotalGastosMesAnterior)} (variação {Percentual(comparacao.VariacaoPercentualGastos)}), " +
                $"receitas {Moeda(comparacao.TotalReceitasMesAnterior)} (variação {Percentual(comparacao.VariacaoPercentualReceitas)}).");
        }
        else
        {
            texto.AppendLine("Não há dados do mês anterior para comparar.");
        }

        texto.AppendLine();
        texto.AppendLine("Gastos por categoria neste mês:");
        if (relatorio.GastosPorCategoria.Count == 0)
            texto.AppendLine("- (nenhum gasto)");

        foreach (var categoria in relatorio.GastosPorCategoria)
        {
            texto.Append($"- {categoria.CategoriaNome}: {Moeda(categoria.Valor)} ({categoria.Percentual.ToString("0.#", PtBr)}% do total)");

            if (comparacao.ExisteDadosMesAnterior)
                texto.Append($"; mês anterior {Moeda(categoria.ValorMesAnterior)}, variação {Percentual(categoria.VariacaoPercentual)}");

            texto.AppendLine();

            if (incluirDescricoes && comparacao.ExisteDadosMesAnterior)
                AdicionarMudancas(texto, categoria);
        }

        texto.AppendLine();
        texto.AppendLine($"Evolução dos últimos {evolucao.Count} meses:");
        foreach (var mes in evolucao)
        {
            texto.AppendLine(
                $"- {NomeMesCurto(mes.Ano, mes.Mes)}: receitas {Moeda(mes.TotalReceitas)}, gastos {Moeda(mes.TotalGastos)}, saldo {Moeda(mes.Saldo)}");
        }

        texto.AppendLine();
        texto.AppendLine("Orçamentos definidos para este mês:");
        if (orcamentos.Count == 0)
            texto.AppendLine("- (nenhum orçamento definido)");

        foreach (var orcamento in orcamentos)
        {
            texto.AppendLine(
                $"- {orcamento.CategoriaNome}: gasto {Moeda(orcamento.ValorGasto)} de um limite de {Moeda(orcamento.ValorLimite)} " +
                $"({orcamento.PercentualConsumido.ToString("0.#", PtBr)}% consumido)");
        }

        return texto.ToString();
    }

    private static void AdicionarMudancas(StringBuilder texto, GastoPorCategoriaDto categoria)
    {
        var principais = (categoria.Detalhes ?? [])
            .Where(d => d.Diferenca != 0)
            .OrderByDescending(d => Math.Abs(d.Diferenca))
            .Take(MaxDescricoesPorCategoria)
            .ToList();

        foreach (var d in principais)
        {
            var sinal = d.Diferenca > 0 ? "+" : "-";
            texto.AppendLine($"    - {d.Descricao}: {sinal}{Moeda(Math.Abs(d.Diferenca))} em relação ao mês anterior");
        }
    }

    private static string Moeda(decimal valor) => valor.ToString("C2", PtBr);

    private static string Percentual(decimal? valor)
        => valor is null ? "não calculável" : $"{valor.Value.ToString("+0.#;-0.#;0", PtBr)}%";

    private static string NomeMes(int ano, int mes) => $"{new DateTime(ano, mes, 1).ToString("MMMM", PtBr)} de {ano}";

    private static string NomeMesCurto(int ano, int mes) => $"{new DateTime(ano, mes, 1).ToString("MMM", PtBr)}/{ano}";
}
