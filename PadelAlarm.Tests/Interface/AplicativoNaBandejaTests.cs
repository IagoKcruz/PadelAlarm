using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Bandeja;
using PadelAlarm.Desktop.Mensagens;
using PadelAlarm.Desktop.Startup;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class AplicativoNaBandejaTests
    {
        private const int WmClose = 0x0010;
        private const int WmQueryEndSession = 0x0011;
        private const int WmEndSession = 0x0016;

        private readonly CenarioDaInterface _cenario = new CenarioDaInterface();

        [Fact]
        public void AberturaRecuperaOVolumeAntesDeIniciarOAgendador()
        {
            ComAplicativo(aplicativo => { });

            Assert.Equal(new[] { "volume 100", "iniciar agendador" }, _cenario.Chamadas.Take(2));
        }

        [Theory]
        [InlineData(45, null, 45)]
        [InlineData(6, null, 6)]
        [InlineData(5, "volume 30", 30)]
        [InlineData(0, "volume 30", 30)]
        [InlineData(null, null, null)]
        public void ComArquivoProtegidoAAberturaSoMexeNoChromeQuaseMudo(
            int? volumeDoChrome,
            string chamadaEsperada,
            int? volumeEmMemoria)
        {
            _cenario.Protegido();
            _cenario.Audio.VolumeDoChrome = volumeDoChrome;

            ComAplicativo(aplicativo => { });

            Assert.Equal(
                chamadaEsperada,
                _cenario.Chamadas.SingleOrDefault(chamada => chamada.StartsWith("volume", StringComparison.Ordinal)));
            ConfiguracaoDeAudio audio = _cenario.Base.Configuracao.Atual.Audio;
            Assert.Equal(volumeEmMemoria, audio.VolumeConhecido ? audio.VolumeMusica : (int?)null);
        }

        [Fact]
        public void ModoEdicaoNaoEstreitaAGradeEOAvisoFicaAbaixoDoCabecalho()
        {
            ComAplicativo(aplicativo =>
            {
                Control grade = aplicativo.Janela.Controls.Find("Matriz", true).Single();
                Size desligado = grade.Size;

                aplicativo.Janela.ModoEdicao.Ligar();
                Assert.Equal(desligado.Width, grade.Width);

                _cenario.Base.Grade.AdicionarHorario(CenarioDeGrade.Hora("08:30"), CenarioDeGrade.Hora("09:45"));
                Application.DoEvents();
                Control cabecalho = aplicativo.Janela.Controls.Find("ModoEdicao", true).Single().Parent;
                Control avisos = aplicativo.Janela.Controls["Avisos"];
                Assert.True(avisos.Visible);
                Assert.Equal(cabecalho.Bottom, avisos.Top);

                aplicativo.Janela.ModoEdicao.Desligar();
                Assert.Equal(desligado.Width, grade.Width);
            });
        }

        [Fact]
        public void NomesUsadosPeloUiAutomationNaoSeRepetemNaJanela()
        {
            ComAplicativo(aplicativo => Assert.Single(aplicativo.Janela.Controls.Find("ModoEdicao", true)));
        }

        [Fact]
        public void FecharAJanelaSoEsconde()
        {
            ComAplicativo(aplicativo =>
            {
                SendMessage(aplicativo.Janela.Handle, WmClose, IntPtr.Zero, IntPtr.Zero);

                Assert.False(aplicativo.Janela.Visible);
                Assert.False(aplicativo.Janela.IsDisposed);
                Assert.DoesNotContain("descartar", _cenario.Chamadas);

                aplicativo.Janela.Abrir();
                Assert.True(aplicativo.Janela.Visible);
            });
        }

        [Fact]
        public void DesligarDescartaOsServicosUmaVez()
        {
            ComAplicativo(aplicativo =>
            {
                _cenario.Mensageiro.Resposta = false;
                aplicativo.Desligar();
                Assert.DoesNotContain("descartar", _cenario.Chamadas);

                _cenario.Mensageiro.Resposta = true;
                aplicativo.Desligar();
                aplicativo.Encerrar();
            });

            Assert.Single(_cenario.Chamadas, chamada => chamada == "descartar");
        }

        [Fact]
        public void DesligamentoDoWindowsDescartaOsServicosSoQuandoConfirmado()
        {
            ComAplicativo(aplicativo =>
            {
                IntPtr janela = aplicativo.Janela.Handle;
                aplicativo.Janela.Hide();
                Assert.Equal(new IntPtr(1), SendMessage(janela, WmQueryEndSession, IntPtr.Zero, IntPtr.Zero));
                SendMessage(janela, WmEndSession, IntPtr.Zero, IntPtr.Zero);
                Assert.DoesNotContain("descartar", _cenario.Chamadas);

                SendMessage(janela, WmQueryEndSession, IntPtr.Zero, IntPtr.Zero);
                SendMessage(janela, WmEndSession, new IntPtr(1), IntPtr.Zero);
                Assert.Contains("descartar", _cenario.Chamadas);
            });
        }

        [Fact]
        public void DesligarTerminaOProcessoEDescartaOContainer()
        {
            ServiceCollection services = new ServiceCollection();
            ConfiguradorDeServicos.Registrar(services, new CaminhosDoApp(@"C:\PadelAlarm"));
            services.AddSingleton<IConfiguracaoRepository>(_cenario.Base.Repository);
            services.AddSingleton<IRegistroDeBips>(_cenario.Registro);
            services.AddSingleton<IMensageiro>(_cenario.Mensageiro);
            services.AddSingleton<IAudioService>(provedor => _cenario.Audio);
            services.AddSingleton<IAgendador>(provedor =>
            {
                // Como o AgendadorService de verdade, que recebe o audio no construtor.
                provedor.GetRequiredService<IAudioService>();
                return _cenario.Agendador;
            });

            ThreadDeTela.Executar(() =>
            {
                ServiceProvider provider = services.BuildServiceProvider();
                using (AplicativoNaBandeja aplicativo =
                    ActivatorUtilities.CreateInstance<AplicativoNaBandeja>(provider, (Action)provider.Dispose))
                using (Timer timer = new Timer { Interval = 50 })
                {
                    CenarioDaInterface.EsconderDaTela(aplicativo);
                    aplicativo.Iniciar();
                    timer.Tick += (remetente, argumentos) => aplicativo.Desligar();
                    timer.Start();
                    Application.Run(aplicativo);
                }
            });

            // O agendador vem antes: ele interrompe o bip, e o audio espera a musica voltar.
            Assert.Equal(
                new[] { "descartar agendador", "descartar audio" },
                _cenario.Chamadas.Skip(_cenario.Chamadas.Count - 2));
        }

        [Fact]
        public void MenuMostraAVersaoEmTresNumeros()
        {
            ComAplicativo(aplicativo => Assert.Matches(@"^Abrir \(versão \d+\.\d+\.\d+\)$", aplicativo.TextoDeAbrir));
        }

        [Fact]
        public void PausaAlternaEAparece()
        {
            ComAplicativo(aplicativo =>
            {
                aplicativo.AlternarPausa();
                Assert.True(_cenario.Agendador.Pausado);
                Assert.Equal("Retomar os bips", aplicativo.TextoDaPausa);

                aplicativo.AlternarPausa();
                Assert.False(_cenario.Agendador.Pausado);
            });
        }

        [Fact]
        public void PausarPelaBandejaPedeConfirmacaoERetomarNao()
        {
            ComAplicativo(aplicativo =>
            {
                _cenario.Mensageiro.Resposta = false;
                aplicativo.AlternarPausaPelaBandeja();
                Assert.False(_cenario.Agendador.Pausado);

                _cenario.Mensageiro.Resposta = true;
                aplicativo.AlternarPausaPelaBandeja();
                Assert.True(_cenario.Agendador.Pausado);

                _cenario.Mensageiro.Resposta = false;
                aplicativo.AlternarPausaPelaBandeja();
                Assert.False(_cenario.Agendador.Pausado);
            });
        }

        [Fact]
        public void EventosDeOutraThreadNaoEsperamATela()
        {
            Horario horario = _cenario.Base.Configuracao.Atual.Grade.Horarios[0];
            Bip bip = new Bip(
                TipoBip.Final, horario, DiaDaSemana.Segunda, CenarioDeGrade.Segunda + horario.Fim, "bip-duplo.wav");
            ComAplicativo(aplicativo =>
            {
                // A thread da tela fica parada aqui: com Invoke, a tarefa nunca terminaria.
                Task tarefa = Task.Run(() =>
                {
                    _cenario.Agendador.Tocar(bip);
                    _cenario.Base.Grade.DefinirTodosOsBipsDaCelula(horario.Id, DiaDaSemana.Terca, false);
                });
                Assert.True(tarefa.Wait(TimeSpan.FromSeconds(10)));
                Application.DoEvents();
            });
        }

        private void ComAplicativo(Action<AplicativoNaBandeja> acao)
        {
            ThreadDeTela.Executar(() =>
            {
                using (AplicativoNaBandeja aplicativo = _cenario.CriarAplicativo())
                {
                    aplicativo.Iniciar();
                    acao(aplicativo);
                }
            });
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr janela, int mensagem, IntPtr wParam, IntPtr lParam);
    }
}
