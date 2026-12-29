using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PadelAlarm.Core.Application;
using PadelAlarm.Infrastructure.Registro;
using PadelAlarm.Tests.Apoio;

namespace PadelAlarm.Tests.Agendador
{
    /// <summary>Agendador real sobre a grade do CenarioDeGrade, sem timer: cada teste avanca o relogio e chama o tick.</summary>
    public sealed class CenarioDoAgendador : IDisposable
    {
        private readonly string _pasta = Path.Combine(Path.GetTempPath(), "PadelAlarm.Tests-" + Guid.NewGuid());

        public CenarioDoAgendador()
        {
            Registro = new RegistroDeBipsEmArquivo(new CaminhosDoApp(_pasta), Base.Relogio);
            Agendador = Criar(Timeout.InfiniteTimeSpan, TimeSpan.FromSeconds(30));
        }

        public CenarioDeGrade Base { get; } = new CenarioDeGrade();

        public AudioServiceFalso Audio { get; } = new AudioServiceFalso();

        public RegistroDeBipsEmArquivo Registro { get; }

        public MarcadorEmMemoria Marcador { get; } = new MarcadorEmMemoria();

        public AgendadorService Agendador { get; private set; }

        public AgendadorService Criar(TimeSpan intervalo, TimeSpan limiteDeReproducao)
        {
            Agendador?.Dispose();
            Agendador = new AgendadorService(
                Base.Grade, Base.Configuracao, Audio, Registro, Base.Relogio, Marcador, intervalo, limiteDeReproducao);
            return Agendador;
        }

        /// <summary>Hora no formato "HH:mm:ss", contada a partir da segunda-feira do cenario.</summary>
        public static DateTime Em(string hora, int dias = 0)
        {
            return CenarioDeGrade.Segunda.AddDays(dias) + TimeSpan.Parse(hora, CultureInfo.InvariantCulture);
        }

        public void IniciarEm(DateTime momento)
        {
            Base.Relogio.Agora = momento;
            Agendador.Iniciar();
        }

        /// <summary>Fecha o app e abre outro sobre os mesmos arquivos, ja com o primeiro tick.</summary>
        public Task ReabrirEm(DateTime momento)
        {
            Criar(Timeout.InfiniteTimeSpan, TimeSpan.FromSeconds(30));
            IniciarEm(momento);
            return Agendador.Verificar();
        }

        public Task TickEm(DateTime momento)
        {
            Base.Relogio.Agora = momento;
            return Agendador.Verificar();
        }

        public IReadOnlyList<string> Linhas(int dias = 0)
        {
            return Registro.LerDia(CenarioDeGrade.Segunda.AddDays(dias));
        }

        public int Contar(string situacao, int dias = 0)
        {
            return Linhas(dias).Count(linha => linha.Substring(10).StartsWith(situacao, StringComparison.Ordinal));
        }

        public void Dispose()
        {
            Agendador.Dispose();
            if (Directory.Exists(_pasta))
            {
                Directory.Delete(_pasta, true);
            }
        }
    }
}
