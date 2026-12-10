using System.Globalization;
using ClosedXML.Excel;
using GastAi.Application.Relatorios;
using GastAi.Contracts.Lancamentos;
using GastAi.Contracts.Relatorios;
using GastAi.Domain.Enums;

namespace GastAi.Infrastructure.Exportacao;

public class RelatorioExcelExporter : IRelatorioExcelExporter
{
    private const string FormatoMoeda = "\"R$\" #,##0.00;[Red]-\"R$\" #,##0.00";
    private const string FormatoPercentual = "0.0%;[Red]-0.0%";
    private const string FormatoData = "dd/MM/yyyy";

    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public byte[] Gerar(RelatorioMensalDto relatorio, IReadOnlyList<LancamentoDto> lancamentos)
    {
        using var workbook = new XLWorkbook();

        MontarResumo(workbook.AddWorksheet("Resumo"), relatorio);
        MontarPorCategoria(workbook.AddWorksheet("Por categoria"), relatorio);
        MontarLancamentos(workbook.AddWorksheet("Lançamentos"), lancamentos);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void MontarResumo(IXLWorksheet planilha, RelatorioMensalDto r)
    {
        var nomeMes = new DateTime(r.Ano, r.Mes, 1).ToString("MMMM 'de' yyyy", PtBr);

        planilha.Cell(1, 1).Value = $"GastAi — Relatório de {nomeMes}";
        planilha.Cell(1, 1).Style.Font.Bold = true;
        planilha.Cell(1, 1).Style.Font.FontSize = 14;

        var linha = 3;
        Linha(planilha, ref linha, "Receitas", r.TotalReceitas);
        Linha(planilha, ref linha, "Gastos", r.TotalGastos);
        Linha(planilha, ref linha, "Saldo do mês", r.Saldo, negrito: true);

        if (r.ComparacaoMesAnterior.ExisteDadosMesAnterior)
        {
            linha++;
            planilha.Cell(linha, 1).Value = "Comparação com o mês anterior";
            planilha.Cell(linha++, 1).Style.Font.Bold = true;

            Linha(planilha, ref linha, "Gastos do mês anterior", r.ComparacaoMesAnterior.TotalGastosMesAnterior);
            LinhaPercentual(planilha, ref linha, "Variação dos gastos", r.ComparacaoMesAnterior.VariacaoPercentualGastos);
            Linha(planilha, ref linha, "Receitas do mês anterior", r.ComparacaoMesAnterior.TotalReceitasMesAnterior);
            LinhaPercentual(planilha, ref linha, "Variação das receitas", r.ComparacaoMesAnterior.VariacaoPercentualReceitas);
            Linha(planilha, ref linha, "Saldo do mês anterior", r.ComparacaoMesAnterior.SaldoMesAnterior);
        }

        planilha.Column(1).Width = 32;
        planilha.Column(2).Width = 18;
    }

    private static void MontarPorCategoria(IXLWorksheet planilha, RelatorioMensalDto r)
    {
        string[] cabecalho = ["Categoria", "Gasto", "% do total", "Mês anterior", "Variação"];
        Cabecalho(planilha, cabecalho);

        var linha = 2;
        foreach (var c in r.GastosPorCategoria)
        {
            planilha.Cell(linha, 1).Value = c.CategoriaNome;
            planilha.Cell(linha, 2).Value = c.Valor;
            planilha.Cell(linha, 3).Value = c.Percentual / 100m;
            planilha.Cell(linha, 4).Value = c.ValorMesAnterior;

            if (c.VariacaoPercentual is not null)
                planilha.Cell(linha, 5).Value = c.VariacaoPercentual.Value / 100m;

            linha++;
        }

        planilha.Column(2).Style.NumberFormat.Format = FormatoMoeda;
        planilha.Column(4).Style.NumberFormat.Format = FormatoMoeda;
        planilha.Column(3).Style.NumberFormat.Format = "0.0%";
        planilha.Column(5).Style.NumberFormat.Format = FormatoPercentual;
        planilha.Columns().AdjustToContents();
        planilha.SheetView.FreezeRows(1);
    }

    private static void MontarLancamentos(IXLWorksheet planilha, IReadOnlyList<LancamentoDto> lancamentos)
    {
        string[] cabecalho = ["Data", "Tipo", "Categoria", "Descrição", "Forma de pagamento", "Parcela", "Valor"];
        Cabecalho(planilha, cabecalho);

        var linha = 2;
        foreach (var l in lancamentos.OrderBy(l => l.Data).ThenBy(l => l.Id))
        {
            planilha.Cell(linha, 1).Value = l.Data.ToDateTime(TimeOnly.MinValue);
            planilha.Cell(linha, 2).Value = l.Tipo == TipoLancamento.Gasto ? "Gasto" : "Receita";
            planilha.Cell(linha, 3).Value = l.CategoriaNome;
            planilha.Cell(linha, 4).Value = l.Descricao;
            planilha.Cell(linha, 5).Value = l.FormaPagamento?.ToString() ?? string.Empty;
            planilha.Cell(linha, 6).Value = l.NumeroParcela is not null ? $"{l.NumeroParcela}/{l.TotalParcelas}" : string.Empty;

            // Gasto negativo e receita positiva, para o total da coluna já bater com o saldo.
            planilha.Cell(linha, 7).Value = l.Tipo == TipoLancamento.Gasto ? -l.Valor : l.Valor;
            linha++;
        }

        planilha.Column(1).Style.NumberFormat.Format = FormatoData;
        planilha.Column(7).Style.NumberFormat.Format = FormatoMoeda;
        planilha.Columns().AdjustToContents();
        planilha.SheetView.FreezeRows(1);

        if (linha > 2)
            planilha.Range(1, 1, linha - 1, cabecalho.Length).SetAutoFilter();
    }

    private static void Cabecalho(IXLWorksheet planilha, string[] titulos)
    {
        for (var i = 0; i < titulos.Length; i++)
        {
            var celula = planilha.Cell(1, i + 1);
            celula.Value = titulos[i];
            celula.Style.Font.Bold = true;
            celula.Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");
        }
    }

    private static void Linha(IXLWorksheet planilha, ref int linha, string rotulo, decimal valor, bool negrito = false)
    {
        planilha.Cell(linha, 1).Value = rotulo;
        planilha.Cell(linha, 2).Value = valor;
        planilha.Cell(linha, 2).Style.NumberFormat.Format = FormatoMoeda;

        if (negrito)
            planilha.Range(linha, 1, linha, 2).Style.Font.Bold = true;

        linha++;
    }

    private static void LinhaPercentual(IXLWorksheet planilha, ref int linha, string rotulo, decimal? percentual)
    {
        planilha.Cell(linha, 1).Value = rotulo;

        if (percentual is not null)
        {
            planilha.Cell(linha, 2).Value = percentual.Value / 100m;
            planilha.Cell(linha, 2).Style.NumberFormat.Format = FormatoPercentual;
        }
        else
        {
            planilha.Cell(linha, 2).Value = "—";
            planilha.Cell(linha, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        }

        linha++;
    }
}
