using GastAi.Application.Categorias;
using GastAi.Application.Lancamentos;
using GastAi.Application.Orcamentos;
using GastAi.Application.Relatorios;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GastAi.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ICategoriaService, CategoriaService>();
        services.AddScoped<ILancamentoService, LancamentoService>();
        services.AddScoped<ICompraAutomaticaService, CompraAutomaticaService>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IRelatorioMensalService, RelatorioMensalService>();
        services.AddScoped<IGastosRecorrentesService, GastosRecorrentesService>();
        services.AddScoped<IEvolucaoService, EvolucaoService>();
        services.AddScoped<IOrcamentoService, OrcamentoService>();

        return services;
    }
}
