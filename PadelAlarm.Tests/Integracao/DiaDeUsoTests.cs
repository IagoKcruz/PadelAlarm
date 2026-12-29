using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Infrastructure.Audio;
using PadelAlarm.Tests.Apoio;
using PadelAlarm.Tests.Audio;
using Xunit;

namespace PadelAlarm.Tests.Integracao
{
    /// <summary>Agendador, grade, config.json e log de verdade funcionando juntos.</summary>
    public sealed class DiaDeUsoTests : IDisposable
    {
        private static readonly DateTime Segunda = CenarioDeGrade.Segunda;

        private readonly AppIntegrado _app = new AppIntegrado();
        private readonly int _primeiro;
        private readonly int _segundo;

        public DiaDeUsoTests()
        {
            _primeiro = _app.CadastrarHorario("06:00", "07:15");
            _segundo = _app.CadastrarHorario("07:15", "08:30");
        }

        public void Dispose()
        {
            _app.Dispose();
        }

        [Fact]
        public async Task ReabrirNoMeioDaManhaContinuaODiaSemRepetirBip()
        {
            await RodarAsync(Em("06:00:00"), Em("07:15:00"));
            _app.Reabrir(Em("07:15:20"));
            await RodarAsync(Em("07:15:20"), Em("09:00:00"));

            Assert.Equal(
                new[] { "07:05:00  TOCOU", "07:15:00  TOCOU", "08:20:00  TOCOU", "08:30:00  TOCOU" },
                _app.ResumoDoLog(Segunda));
            Assert.Equal(
                new[] { "bip-simples.wav", "bip-duplo.wav", "bip-simples.wav", "bip-duplo.wav" },
                _app.Audio.Tocados);
        }

        [Fact]
        public async Task PrimeiroTickDepoisDeUmaNoiteDesligadoLimpaODiscoEPreservaOCadeado()
        {
            _app.Grade.DesativarDia(DiaDaSemana.Segunda);
            _app.Grade.DefinirCadeado(_segundo, DiaDaSemana.Segunda, true);

            DateTime proximaSegunda = Em("05:00:00").AddDays(7);
            _app.Reabrir(proximaSegunda);
            await RodarAsync(proximaSegunda, proximaSegunda.AddHours(4));

            Assert.False(_app.CelulaNoDisco(_primeiro, DiaDaSemana.Segunda).PossuiAlteracao);
            Assert.False(_app.CelulaNoDisco(_segundo, DiaDaSemana.Segunda).FinalLigado);
            Assert.Equal(new[] { "07:05:00  TOCOU", "07:15:00  TOCOU" }, _app.ResumoDoLog(proximaSegunda));
        }

        [Fact]
        public async Task ViradaDeDomingoParaSegundaComOAppAberto()
        {
            DateTime domingo = Segunda.AddDays(6);
            DateTime proximaSegunda = Segunda.AddDays(7);
            int noturno = _app.CadastrarHorario("23:30", "00:45");
            _app.Relogio.Agora = domingo.AddHours(22);
            _app.Grade.DefinirBipDaCelula(noturno, DiaDaSemana.Domingo, TipoBip.Final, false);

            await RodarAsync(domingo.AddHours(22), proximaSegunda.AddHours(1));

            Assert.Empty(_app.Log(domingo));
            Assert.Equal(new[] { "00:35:00  TOCOU" }, _app.ResumoDoLog(proximaSegunda));
            Assert.False(_app.CelulaNoDisco(noturno, DiaDaSemana.Domingo).PossuiAlteracao);

            await _app.TickEm(proximaSegunda.AddDays(7).AddMinutes(44));
            await _app.TickEm(proximaSegunda.AddDays(7).AddMinutes(45));
            Assert.Contains("00:45:00  TOCOU", _app.ResumoDoLog(proximaSegunda.AddDays(7)));
        }

        [Fact]
        public async Task AlteracaoComOAgendadorRodandoValeNoProximoTick()
        {
            await RodarAsync(Em("06:00:00"), Em("07:09:00"));
            _app.Configuracao.Alterar(atual => atual.ComPadraoGlobal(new ConfiguracaoBip(somFinal: "gongo.wav")));
            _app.Grade.DefinirBipDaCelula(_segundo, DiaDaSemana.Segunda, TipoBip.PreFinal, false);

            await AvancarAsync(Em("07:09:01"), Em("08:29:59"));

            Assert.Equal(new[] { "bip-simples.wav", "gongo.wav" }, _app.Audio.Tocados);
        }

        [Fact]
        public async Task ConfigPresoNaViradaNaoImpedeOBipEOResetETentadoDeNovo()
        {
            DateTime terca = Segunda.AddDays(1);
            int noturno = _app.CadastrarHorario("22:45", "00:00");
            _app.Grade.DefinirTodosOsBipsDaCelula(_primeiro, DiaDaSemana.Segunda, false);
            _app.Relogio.Agora = terca.AddSeconds(-1);
            _app.Agendador.Iniciar();

            using (File.Open(_app.Pasta.Config, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                await _app.TickEm(terca);
            }

            Assert.Equal(new[] { "00:00:00  FALHA", "00:00:00  TOCOU" }, _app.ResumoDoLog(terca).OrderBy(linha => linha));

            await _app.TickEm(terca.AddSeconds(1));
            Assert.False(_app.CelulaNoDisco(_primeiro, DiaDaSemana.Segunda).PossuiAlteracao);
            Assert.True(_app.Efetiva(noturno, DiaDaSemana.Terca).FinalLigado);
        }

        [Fact]
        public async Task FecharNoMeioDoBipRegistraEReabreNormalmente()
        {
            _app.Audio.AoTocar = token => Task.Delay(Timeout.Infinite, token);
            _app.Relogio.Agora = Em("07:04:59");
            _app.Agendador.Iniciar();
            Task tocando = _app.TickEm(Em("07:05:00"));

            _app.Fechar();
            await tocando;
            Assert.Equal(new[] { "07:05:00  NAO TOCOU" }, _app.ResumoDoLog(Segunda));

            _app.Audio.AoTocar = token => Task.CompletedTask;
            _app.Reabrir(Em("07:06:00"));
            await RodarAsync(Em("07:06:00"), Em("07:16:00"));
            Assert.Equal(new[] { "07:05:00  NAO TOCOU", "07:15:00  TOCOU" }, _app.ResumoDoLog(Segunda));
        }

        [Fact]
        public async Task AudioServiceRealFazDuckingNoBipAgendadoESomAusenteVaiParaOLog()
        {
            // So as pontas que falam com o Windows sao falsas: nenhum som sai e nenhum volume muda.
            CoreAudioFalso coreAudio = new CoreAudioFalso();
            ReprodutorFalso reprodutor = new ReprodutorFalso();
            SessaoFalsa chrome = new SessaoFalsa(0.6f);
            coreAudio.Sessoes[CoreAudioFalso.Padrao].Add(chrome);
            _app.Configuracao.Alterar(atual => atual.ComAudio(new ConfiguracaoDeAudio(60)));
            Directory.CreateDirectory(_app.Pasta.Caminhos.PastaSons);
            File.WriteAllText(Path.Combine(_app.Pasta.Caminhos.PastaSons, ConfiguracaoBip.SomFinalPadrao), "falso");
            _app.CriarAudio = provedor => new AudioService(
                provedor.GetRequiredService<CaminhosDoApp>(),
                provedor.GetRequiredService<IRegistroDeBips>(),
                coreAudio,
                reprodutor,
                new CronometroFalso());

            _app.Reabrir(Em("07:00:00"));
            await RodarAsync(Em("07:00:00"), Em("07:05:30"));
            Assert.Empty(chrome.Historico);

            await AvancarAsync(Em("07:05:31"), Em("07:15:30"));

            Assert.Contains(0f, chrome.Historico);
            Assert.Equal(0.6f, chrome.Volume);
            Assert.Single(reprodutor.Dispositivos);
            Assert.Equal(new[] { "07:05:00  FALHA", "07:15:00  TOCOU" }, _app.ResumoDoLog(Segunda));
            Assert.Contains(ConfiguracaoBip.SomPreFinalPadrao, _app.Log(Segunda)[0]);
        }

        private static DateTime Em(string hora)
        {
            return Segunda + TimeSpan.Parse(hora, CultureInfo.InvariantCulture);
        }

        private Task RodarAsync(DateTime inicio, DateTime fim)
        {
            _app.Relogio.Agora = inicio;
            _app.Agendador.Iniciar();
            return AvancarAsync(inicio, fim);
        }

        private async Task AvancarAsync(DateTime inicio, DateTime fim)
        {
            for (DateTime momento = inicio; momento <= fim; momento = momento.AddSeconds(1))
            {
                await _app.TickEm(momento);
            }
        }
    }
}
