using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests.Agendador
{
    public sealed class AgendadorServiceTests : IDisposable
    {
        private static readonly TimeSpan EsperaMaxima = TimeSpan.FromSeconds(10);

        private readonly CenarioDoAgendador _cenario = new CenarioDoAgendador();

        public void Dispose()
        {
            _cenario.Dispose();
        }

        [Fact]
        public async Task ManhaInteiraTocaCadaBipUmaVez()
        {
            _cenario.IniciarEm(CenarioDoAgendador.Em("06:00:00"));
            for (int segundo = 0; segundo <= 3 * 60 * 60; segundo++)
            {
                await _cenario.TickEm(CenarioDoAgendador.Em("06:00:00").AddSeconds(segundo));
            }

            Assert.Equal(
                new[]
                {
                    "07:05:00  TOCOU      pré-final de quadra do horário 06:00-07:15 (bip-simples.wav)",
                    "07:15:00  TOCOU      final de quadra do horário 06:00-07:15 (bip-duplo.wav)",
                    "08:20:00  TOCOU      pré-final de quadra do horário 07:15-08:30 (bip-simples.wav)",
                    "08:30:00  TOCOU      final de quadra do horário 07:15-08:30 (bip-duplo.wav)"
                },
                _cenario.Linhas());
        }

        [Fact]
        public async Task PreFinalSobrescritoNoHorarioTocaNaMinutagemNova()
        {
            _cenario.Base.Grade.ConfigurarPreFinal(_cenario.Base.Primeiro, null, 5, false);
            _cenario.IniciarEm(CenarioDoAgendador.Em("07:00:00"));

            await _cenario.TickEm(CenarioDoAgendador.Em("07:09:59"));
            Assert.Empty(_cenario.Audio.Tocados);

            await _cenario.TickEm(CenarioDoAgendador.Em("07:10:00"));
            Assert.Single(_cenario.Audio.Tocados);
        }

        [Fact]
        public async Task EventoLevaOBipEAHora()
        {
            BipTocadoEventArgs recebido = null;
            _cenario.Agendador.BipTocado += (remetente, argumentos) => recebido = argumentos;
            _cenario.IniciarEm(CenarioDoAgendador.Em("07:14:59"));

            await _cenario.TickEm(CenarioDoAgendador.Em("07:15:01"));

            Assert.Equal(TipoBip.Final, recebido.Bip.Tipo);
            Assert.Equal(CenarioDoAgendador.Em("07:15:01"), recebido.TocadoEm);
        }

        [Theory]
        [InlineData("07:16:00", 1, 0)]
        [InlineData("07:16:01", 0, 1)]
        [InlineData("07:55:00", 0, 1)]
        public async Task AoAcordarSoTocaDentroDaTolerancia(string acordou, int tocados, int descartados)
        {
            _cenario.IniciarEm(CenarioDoAgendador.Em("07:10:00"));

            await _cenario.TickEm(CenarioDoAgendador.Em(acordou));
            await _cenario.TickEm(CenarioDoAgendador.Em(acordou).AddSeconds(1));

            Assert.Equal(tocados, _cenario.Audio.Tocados.Count);
            Assert.Equal(tocados, _cenario.Contar("TOCOU"));
            Assert.Equal(descartados, _cenario.Contar("NAO TOCOU"));
        }

        [Fact]
        public async Task SaltoDeAnosNaoInundaOLogNemTocaNada()
        {
            _cenario.IniciarEm(new DateTime(2009, 1, 1));

            await _cenario.TickEm(CenarioDoAgendador.Em("12:00:00"));

            Assert.Empty(_cenario.Audio.Tocados);
            Assert.Equal(1, _cenario.Contar("FALHA"));
            Assert.Equal(4, _cenario.Contar("NAO TOCOU"));
        }

        [Fact]
        public async Task RelogioAtrasadoNaoRepeteOBipQueJaTocou()
        {
            _cenario.IniciarEm(CenarioDoAgendador.Em("07:14:59"));
            await _cenario.TickEm(CenarioDoAgendador.Em("07:15:00"));

            for (int volta = 0; volta < 3; volta++)
            {
                await _cenario.TickEm(CenarioDoAgendador.Em("07:14:00"));
                await _cenario.TickEm(CenarioDoAgendador.Em("07:15:00"));
            }

            Assert.Single(_cenario.Audio.Tocados);
            Assert.Equal(3, _cenario.Contar("NAO TOCOU"));
        }

        [Fact]
        public async Task RelogioAdiantadoPorEnganoECorrigidoAindaTocaOsBipsPulados()
        {
            _cenario.IniciarEm(CenarioDoAgendador.Em("07:00:00"));
            await _cenario.TickEm(CenarioDoAgendador.Em("08:00:00"));
            Assert.Empty(_cenario.Audio.Tocados);

            await _cenario.TickEm(CenarioDoAgendador.Em("07:01:00"));
            await _cenario.TickEm(CenarioDoAgendador.Em("07:05:00"));
            await _cenario.TickEm(CenarioDoAgendador.Em("07:15:00"));

            Assert.Equal(2, _cenario.Audio.Tocados.Count);
        }

        [Fact]
        public async Task RelogioCorrigidoParaAHoraExataDoBipNaoOPerde()
        {
            _cenario.IniciarEm(CenarioDoAgendador.Em("09:00:00"));

            await _cenario.TickEm(CenarioDoAgendador.Em("07:15:00"));

            Assert.Single(_cenario.Audio.Tocados);
        }

        [Fact]
        public async Task ViradaDoDiaLimpaATemporariaEPreservaOCadeado()
        {
            GradeService grade = _cenario.Base.Grade;
            _cenario.IniciarEm(CenarioDoAgendador.Em("05:00:00"));
            grade.DefinirTodosOsBipsDaCelula(_cenario.Base.Primeiro, DiaDaSemana.Segunda, false);
            grade.DefinirTodosOsBipsDaCelula(_cenario.Base.Segundo, DiaDaSemana.Segunda, false);
            grade.DefinirCadeado(_cenario.Base.Segundo, DiaDaSemana.Segunda, true);

            await _cenario.TickEm(CenarioDoAgendador.Em("23:59:59"));
            Assert.True(ObterCelula(_cenario.Base.Primeiro).PossuiAlteracao);
            Assert.Empty(_cenario.Linhas());

            await _cenario.TickEm(CenarioDoAgendador.Em("00:00:00", 1));
            Assert.False(ObterCelula(_cenario.Base.Primeiro).PossuiAlteracao);
            Assert.True(ObterCelula(_cenario.Base.Segundo).CadeadoFechado);

            await _cenario.TickEm(CenarioDoAgendador.Em("06:00:00", 7));
            await _cenario.TickEm(CenarioDoAgendador.Em("07:15:00", 7));
            await _cenario.TickEm(CenarioDoAgendador.Em("08:30:00", 7));
            Assert.Equal(1, _cenario.Contar("TOCOU", 7));
        }

        [Fact]
        public async Task BipDasMeiaNoiteDesativadoContinuaMudoDepoisDaVirada()
        {
            int id = AdicionarHorario("22:45", "00:00");
            _cenario.IniciarEm(CenarioDoAgendador.Em("22:00:00"));
            _cenario.Base.Grade.DefinirBipDaCelula(id, DiaDaSemana.Segunda, TipoBip.Final, false);

            await _cenario.TickEm(CenarioDoAgendador.Em("23:59:59"));
            await _cenario.TickEm(CenarioDoAgendador.Em("00:00:01", 1));
            Assert.Equal(0, _cenario.Contar("TOCOU", 1));

            await _cenario.TickEm(CenarioDoAgendador.Em("23:59:59", 1));
            await _cenario.TickEm(CenarioDoAgendador.Em("00:00:00", 2));
            Assert.Equal(1, _cenario.Contar("TOCOU", 2));
        }

        [Fact]
        public async Task AcordarDepoisDaViradaNaoListaBipDesativadoNaVespera()
        {
            int id = AdicionarHorario("23:30", "00:45");
            _cenario.IniciarEm(CenarioDoAgendador.Em("23:00:00"));
            _cenario.Base.Grade.DefinirTodosOsBipsDaCelula(id, DiaDaSemana.Segunda, false);

            await _cenario.TickEm(CenarioDoAgendador.Em("03:00:00", 1));

            Assert.Empty(_cenario.Linhas(1));
            Assert.False(ObterCelula(id).PossuiAlteracao);
        }

        [Fact]
        public async Task BipsDaPausaSaoDescartadosERetomarVoltaATocar()
        {
            _cenario.IniciarEm(CenarioDoAgendador.Em("07:00:00"));
            _cenario.Agendador.Pausar();
            Assert.True(_cenario.Agendador.Pausado);
            await _cenario.TickEm(CenarioDoAgendador.Em("07:05:00"));

            // Vence na pausa, mas o tick so chega depois de retomar.
            _cenario.Base.Relogio.Agora = CenarioDoAgendador.Em("07:15:00").AddMilliseconds(200);
            _cenario.Agendador.Retomar();
            await _cenario.TickEm(CenarioDoAgendador.Em("07:15:01"));
            Assert.Empty(_cenario.Audio.Tocados);
            Assert.Equal(2, _cenario.Contar("NAO TOCOU"));

            await _cenario.TickEm(CenarioDoAgendador.Em("08:20:00"));
            Assert.Single(_cenario.Audio.Tocados);
        }

        [Fact]
        public async Task RelogioAtrasadoLogoDepoisDeRetomarNaoDeixaOAppMudo()
        {
            _cenario.IniciarEm(CenarioDoAgendador.Em("12:00:00"));
            _cenario.Agendador.Pausar();
            _cenario.Agendador.Retomar();

            await _cenario.TickEm(CenarioDoAgendador.Em("07:00:00"));
            await _cenario.TickEm(CenarioDoAgendador.Em("07:15:00"));

            Assert.NotEmpty(_cenario.Audio.Tocados);
        }

        [Fact]
        public async Task FalhaNoAudioVaiParaOLogEOProximoBipToca()
        {
            _cenario.IniciarEm(CenarioDoAgendador.Em("07:04:59"));
            _cenario.Audio.AoTocar = token => throw new InvalidOperationException("sem dispositivo");
            await _cenario.TickEm(CenarioDoAgendador.Em("07:05:00"));

            _cenario.Audio.AoTocar = token => Task.CompletedTask;
            await _cenario.TickEm(CenarioDoAgendador.Em("07:15:00"));

            Assert.Equal(1, _cenario.Contar("FALHA"));
            Assert.Equal(1, _cenario.Contar("TOCOU"));
        }

        [Fact]
        public async Task AudioBloqueadoNaoSeguraOTickNemORelogio()
        {
            using (ManualResetEventSlim liberar = new ManualResetEventSlim())
            {
                _cenario.IniciarEm(CenarioDoAgendador.Em("07:04:59"));
                _cenario.Audio.AoTocar = token =>
                {
                    liberar.Wait(EsperaMaxima, CancellationToken.None);
                    return Task.CompletedTask;
                };
                Task bloqueado = _cenario.TickEm(CenarioDoAgendador.Em("07:05:00"));
                Assert.False(bloqueado.IsCompleted);

                Task seguinte = _cenario.TickEm(CenarioDoAgendador.Em("07:15:00"));
                Assert.False(seguinte.IsCompleted);

                liberar.Set();
                await Task.WhenAll(bloqueado, seguinte);
                Assert.Equal(2, _cenario.Contar("TOCOU"));
            }
        }

        [Fact]
        public async Task AudioTravadoVaiParaOLogComoFalha()
        {
            _cenario.Criar(Timeout.InfiniteTimeSpan, TimeSpan.FromMilliseconds(50));
            _cenario.Audio.AoTocar = token => new TaskCompletionSource<bool>().Task;
            _cenario.IniciarEm(CenarioDoAgendador.Em("07:04:59"));

            await _cenario.TickEm(CenarioDoAgendador.Em("07:05:00"));

            Assert.Equal(1, _cenario.Contar("FALHA"));
        }

        [Fact]
        public async Task TickConcorrenteNaoDisparaDeNovo()
        {
            _cenario.IniciarEm(CenarioDoAgendador.Em("07:04:59"));
            _cenario.Base.Relogio.Agora = CenarioDoAgendador.Em("07:05:00");

            await Task.WhenAll(Enumerable.Range(0, 20).Select(numero => Task.Run(() => _cenario.Agendador.Verificar())));

            Assert.Single(_cenario.Audio.Tocados);
        }

        [Fact]
        public async Task PausarNaoEsperaUmTickPresoNoReset()
        {
            using (ManualResetEventSlim entrou = new ManualResetEventSlim())
            using (ManualResetEventSlim liberar = new ManualResetEventSlim())
            {
                _cenario.IniciarEm(CenarioDoAgendador.Em("09:00:00"));
                _cenario.Base.Grade.DefinirTodosOsBipsDaCelula(_cenario.Base.Primeiro, DiaDaSemana.Segunda, false);
                _cenario.Base.Configuracao.ConfiguracaoAlterada += (remetente, argumentos) =>
                {
                    entrou.Set();
                    liberar.Wait(EsperaMaxima);
                };
                Task tick = Task.Run(() => _cenario.TickEm(CenarioDoAgendador.Em("00:00:00", 1)));
                Assert.True(entrou.Wait(EsperaMaxima));

                Task pausa = Task.Run(() => _cenario.Agendador.Pausar());
                Task primeira = await Task.WhenAny(pausa, Task.Delay(EsperaMaxima));
                liberar.Set();
                await tick;

                Assert.Same(pausa, primeira);
            }
        }

        [Fact]
        public async Task FalhaRepetidaNoResetGeraUmaLinhaENaoImpedeOBip()
        {
            _cenario.IniciarEm(CenarioDoAgendador.Em("09:00:00"));
            _cenario.Base.Grade.DefinirTodosOsBipsDaCelula(_cenario.Base.Primeiro, DiaDaSemana.Segunda, false);
            _cenario.Base.Repository.FalhaAoSalvar = new InvalidOperationException("disco cheio");

            await _cenario.TickEm(CenarioDoAgendador.Em("07:04:58", 1));
            await _cenario.TickEm(CenarioDoAgendador.Em("07:04:59", 1));
            await _cenario.TickEm(CenarioDoAgendador.Em("07:05:00", 1));

            Assert.Equal(1, _cenario.Contar("FALHA", 1));
            Assert.Equal(1, _cenario.Contar("TOCOU", 1));
        }

        [Fact]
        public async Task PararSilenciaEReiniciarNaoRecuperaBipsAntigos()
        {
            _cenario.IniciarEm(CenarioDoAgendador.Em("07:00:00"));
            _cenario.Agendador.Parar();
            await _cenario.TickEm(CenarioDoAgendador.Em("07:05:00"));

            _cenario.IniciarEm(CenarioDoAgendador.Em("07:05:30"));
            await _cenario.TickEm(CenarioDoAgendador.Em("07:05:31"));

            Assert.Empty(_cenario.Audio.Tocados);
        }

        [Theory]
        [InlineData("07:15:20", 1, 0)]
        [InlineData("07:16:00", 1, 0)]
        [InlineData("07:16:01", 0, 1)]
        [InlineData("07:25:00", 0, 1)]
        public async Task BipVencidoComOAppFechadoTocaAteUmMinutoEDepoisSoAnota(string abriu, int tocou, int anotou)
        {
            _cenario.IniciarEm(CenarioDoAgendador.Em("07:14:00"));
            await _cenario.TickEm(CenarioDoAgendador.Em("07:14:00"));
            await _cenario.TickEm(CenarioDoAgendador.Em("07:14:50"));

            await _cenario.ReabrirEm(CenarioDoAgendador.Em(abriu));
            await _cenario.TickEm(CenarioDoAgendador.Em(abriu).AddSeconds(1));

            Assert.Equal(tocou, _cenario.Audio.Tocados.Count);
            Assert.Equal(anotou, _cenario.Contar("NAO TOCOU"));
            Assert.Equal(
                anotou,
                _cenario.Linhas().Count(
                    linha => linha.EndsWith("o PadelAlarm estava fechado", StringComparison.Ordinal)));
        }

        [Fact]
        public async Task ReabrirLogoDepoisDoBipNaoORepete()
        {
            _cenario.IniciarEm(CenarioDoAgendador.Em("07:14:59"));
            await _cenario.TickEm(CenarioDoAgendador.Em("07:14:59"));
            await _cenario.TickEm(CenarioDoAgendador.Em("07:15:00"));

            await _cenario.ReabrirEm(CenarioDoAgendador.Em("07:15:20"));

            Assert.Single(_cenario.Audio.Tocados);
            Assert.Single(_cenario.Linhas());
        }

        [Fact]
        public async Task PrimeiraAberturaEMarcadorNoFuturoComecamDeAgora()
        {
            await _cenario.ReabrirEm(CenarioDoAgendador.Em("07:15:20"));
            _cenario.Marcador.Gravar(CenarioDoAgendador.Em("12:00:00", 30));
            await _cenario.ReabrirEm(CenarioDoAgendador.Em("08:30:20"));
            Assert.Empty(_cenario.Linhas());

            await _cenario.ReabrirEm(CenarioDoAgendador.Em("08:31:00"));
            Assert.Empty(_cenario.Linhas());
        }

        [Fact]
        public async Task FechadoPorDiasListaSoAsUltimas24HorasEDizOMotivo()
        {
            _cenario.IniciarEm(CenarioDoAgendador.Em("12:00:00"));
            await _cenario.TickEm(CenarioDoAgendador.Em("12:00:00"));

            await _cenario.ReabrirEm(CenarioDoAgendador.Em("12:00:00", 5));

            Assert.Empty(_cenario.Audio.Tocados);
            Assert.Equal(4, _cenario.Contar("NAO TOCOU", 5));
            Assert.Contains("fechado por mais de 24 horas", _cenario.Linhas(5)[0]);
        }

        [Fact]
        public async Task DesligarInterrompeOSomEmAndamento()
        {
            _cenario.Audio.AoTocar = token => Task.Delay(Timeout.Infinite, token);
            _cenario.IniciarEm(CenarioDoAgendador.Em("07:04:59"));
            Task tocando = _cenario.TickEm(CenarioDoAgendador.Em("07:05:00"));

            _cenario.Agendador.Dispose();
            Task primeira = await Task.WhenAny(tocando, Task.Delay(EsperaMaxima));

            Assert.Same(tocando, primeira);
            Assert.Equal(1, _cenario.Contar("NAO TOCOU"));
        }

        [Fact]
        public void TimerDisparaSozinho()
        {
            using (ManualResetEventSlim tocou = new ManualResetEventSlim())
            {
                AgendadorService agendador = _cenario.Criar(TimeSpan.FromMilliseconds(20), EsperaMaxima);
                agendador.BipTocado += (remetente, argumentos) => tocou.Set();
                _cenario.IniciarEm(CenarioDoAgendador.Em("07:15:00"));

                Assert.True(tocou.Wait(EsperaMaxima));
                Assert.Single(_cenario.Audio.Tocados);
            }
        }

        private int AdicionarHorario(string inicio, string fim)
        {
            int id = _cenario.Base.Grade.AdicionarHorario(CenarioDeGrade.Hora(inicio), CenarioDeGrade.Hora(fim)).Id;
            _cenario.Base.Grade.ReplicarParaSemana();
            return id;
        }

        private CelulaGrade ObterCelula(int horarioId)
        {
            return _cenario.Base.Configuracao.Atual.Grade.ObterCelula(horarioId, DiaDaSemana.Segunda);
        }
    }
}
