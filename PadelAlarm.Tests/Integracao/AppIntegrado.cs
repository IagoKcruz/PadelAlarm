using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Startup;
using PadelAlarm.Tests.Agendador;
using PadelAlarm.Tests.Apoio;
using PadelAlarm.Tests.Persistencia;

namespace PadelAlarm.Tests.Integracao
{
    /// <summary>
    /// O container de producao em uma pasta temporaria, trocando so o audio, o relogio e o timer do agendador.
    /// Reabrir descarta o container e cria outro sobre os mesmos arquivos, como fechar e abrir o programa.
    /// </summary>
    internal sealed class AppIntegrado : IDisposable
    {
        private ServiceProvider _provider;

        public AppIntegrado()
        {
            Relogio = new RelogioFalso(CenarioDeGrade.Segunda.AddHours(5));
            CriarAudio = provedor => Audio;
            Abrir();
        }

        public PastaTemporaria Pasta { get; } = new PastaTemporaria();

        public RelogioFalso Relogio { get; }

        public AudioServiceFalso Audio { get; } = new AudioServiceFalso();

        /// <summary>Vale a partir da proxima abertura.</summary>
        public Func<IServiceProvider, IAudioService> CriarAudio { get; set; }

        public IGradeService Grade
        {
            get { return _provider.GetRequiredService<IGradeService>(); }
        }

        public IConfiguracaoService Configuracao
        {
            get { return _provider.GetRequiredService<IConfiguracaoService>(); }
        }

        public AgendadorService Agendador
        {
            get { return (AgendadorService)_provider.GetRequiredService<IAgendador>(); }
        }

        public int CadastrarHorario(string inicio, string fim)
        {
            int id = Grade.AdicionarHorario(CenarioDeGrade.Hora(inicio), CenarioDeGrade.Hora(fim)).Id;
            Grade.ReplicarParaSemana(new[] { id });
            return id;
        }

        public void Reabrir(DateTime momento)
        {
            Fechar();
            Relogio.Agora = momento;
            Abrir();
        }

        public void Fechar()
        {
            _provider.Dispose();
        }

        public Task TickEm(DateTime momento)
        {
            Relogio.Agora = momento;
            return Agendador.Verificar();
        }

        public ConfiguracaoBip Efetiva(int horarioId, DiaDaSemana dia)
        {
            return Grade.ObterEstadoDaCelula(horarioId, dia).Configuracao;
        }

        public CelulaGrade CelulaNoDisco(int horarioId, DiaDaSemana dia)
        {
            using (ServiceProvider outro = CriarProvider())
            {
                return outro.GetRequiredService<IConfiguracaoRepository>().Carregar().Grade.ObterCelula(horarioId, dia);
            }
        }

        /// <summary>Hora e situacao de cada linha do log, sem a descricao.</summary>
        public IEnumerable<string> ResumoDoLog(DateTime dia)
        {
            return Log(dia).Select(linha => linha.Substring(0, 19).TrimEnd());
        }

        public IReadOnlyList<string> Log(DateTime dia)
        {
            using (ServiceProvider outro = CriarProvider())
            {
                return outro.GetRequiredService<IRegistroDeBips>().LerDia(dia);
            }
        }

        public void Dispose()
        {
            Fechar();
            Pasta.Dispose();
        }

        private void Abrir()
        {
            _provider = CriarProvider();
        }

        private ServiceProvider CriarProvider()
        {
            ServiceCollection services = new ServiceCollection();
            ConfiguradorDeServicos.Registrar(services, Pasta.Caminhos);
            services.AddSingleton<IRelogio>(Relogio);
            services.AddSingleton(CriarAudio);

            // Com o timer de producao, um tick real cairia entre os ticks do teste.
            services.AddSingleton<IAgendador>(provedor => new AgendadorService(
                provedor.GetRequiredService<IGradeService>(),
                provedor.GetRequiredService<IConfiguracaoService>(),
                provedor.GetRequiredService<IAudioService>(),
                provedor.GetRequiredService<IRegistroDeBips>(),
                provedor.GetRequiredService<IRelogio>(),
                provedor.GetRequiredService<IMarcadorDeVerificacao>(),
                Timeout.InfiniteTimeSpan,
                TimeSpan.FromSeconds(30)));
            return services.BuildServiceProvider();
        }
    }
}
