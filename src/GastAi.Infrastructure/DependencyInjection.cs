using GastAi.Application.Abstractions;
using GastAi.Application.Insights;
using GastAi.Application.Relatorios;
using GastAi.Infrastructure.Exportacao;
using GastAi.Infrastructure.Insights;
using GastAi.Infrastructure.Persistence;
using GastAi.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GastAi.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Lê a connection string em tempo de resolução (via IServiceProvider), não aqui — em cenários de teste
        // (WebApplicationFactory) a configuração ainda recebe overrides depois deste método rodar e antes do Build().
        services.AddDbContext<GastAiDbContext>((sp, options) =>
        {
            var connectionString = sp.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection")
                ?? "Data Source=App_Data/gastai.db";

            options.UseSqlite(connectionString);
        });

        services.AddScoped<ICategoriaRepository, CategoriaRepository>();
        services.AddScoped<ILancamentoRepository, LancamentoRepository>();
        services.AddScoped<IOrcamentoRepository, OrcamentoRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IRelatorioExcelExporter, RelatorioExcelExporter>();

        // Análise com IA (Gemini). Configuração lida só ao resolver, como a connection string acima.
        services.AddSingleton(sp =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            return new GeminiOptions
            {
                ApiKey = config["Gemini:ApiKey"],
                Modelo = config["Gemini:Modelo"] is { Length: > 0 } modelo ? modelo : GeminiOptions.ModeloPadrao,
                UrlBase = config["Gemini:UrlBase"] is { Length: > 0 } url ? url : new GeminiOptions().UrlBase,
            };
        });
        services.AddSingleton<IGeradorDeTexto>(sp => new GeminiGeradorDeTexto(
            new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(2) })
            {
                Timeout = TimeSpan.FromSeconds(40),
            },
            sp.GetRequiredService<GeminiOptions>()));
        services.AddSingleton(sp => new AnaliseFinanceiraOptions
        {
            IncluirDescricoes = bool.TryParse(sp.GetRequiredService<IConfiguration>()["Analise:IncluirDescricoes"], out var incluir) && incluir,
        });

        return services;
    }
}
