using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop;
using PadelAlarm.Desktop.Telas;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class SonsPresenterTests
    {
        private readonly CenarioDaConfiguracaoGlobal _cenario = new CenarioDaConfiguracaoGlobal();

        private SonsPresenter Presenter
        {
            get { return _cenario.Presenter.Sons; }
        }

        [Fact]
        public void CadaListaMudaSoOSeuSom()
        {
            Presenter.EscolherSom(TipoBip.PreFinal, "bip-duplo.wav");
            Assert.Equal("bip-duplo.wav", _cenario.Padrao.SomPreFinal);
            Assert.Equal(ConfiguracaoBip.SomFinalPadrao, _cenario.Padrao.SomFinal);

            Presenter.EscolherSom(TipoBip.Final, "bip-simples.wav");
            Assert.Equal("bip-duplo.wav", _cenario.Padrao.SomPreFinal);
            Assert.Equal("bip-simples.wav", _cenario.Padrao.SomFinal);
        }

        [Fact]
        public void SomQueSumiuOuNaoFoiEscolhidoApareceNaLista()
        {
            _cenario.Interface.Base.Configuracao.Alterar(atual => atual.ComPadraoGlobal(
                new ConfiguracaoBip(somPreFinal: "sumiu.wav", somFinal: null)));
            _cenario.Presenter.Atualizar();

            Assert.Equal(
                Modelo.Preencher(Textos.SomArquivoNaoEncontrado, "sumiu.wav"),
                CenarioDaConfiguracaoGlobal.ObterSelecionada(_cenario.View.SomPreFinal));
            Assert.Equal(
                Textos.EscolhaUmSom, CenarioDaConfiguracaoGlobal.ObterSelecionada(_cenario.View.SomFinal));
        }

        [Fact]
        public async Task SemOModoEdicaoNadaAcontece()
        {
            _cenario.Interface.ModoEdicao.Desligar();
            _cenario.Interface.Seletor.Arquivo = @"E:\sino.wav";
            Presenter.EscolherSom(TipoBip.Final, "bip-simples.wav");
            await Presenter.TestarAsync(TipoBip.Final);
            await Presenter.AdicionarAsync();

            Assert.Equal(ConfiguracaoBip.SomFinalPadrao, _cenario.Padrao.SomFinal);
            Assert.Equal(0, _cenario.Interface.Seletor.Aberturas);
            Assert.Empty(_cenario.Interface.Chamadas);
        }

        [Fact]
        public async Task OTesteGravaOPendenteETocaOSomDoBipPedido()
        {
            _cenario.MoverVolume(40);
            _cenario.View.Digitar(17);
            await Presenter.TestarAsync(TipoBip.PreFinal);
            await Presenter.TestarAsync(TipoBip.Final);

            Assert.Equal(
                new[] { "volume 40", "volume 40", "testar bip-simples.wav", "testar bip-duplo.wav" }, _cenario.Interface.Chamadas);
            Assert.Equal(40, _cenario.Interface.Audio.AudioDoUltimoTeste.VolumeMusica);
            Assert.Equal(17, _cenario.Padrao.MinutosPreFinal);
        }

        [Fact]
        public async Task ComVolumeDesconhecidoOTesteAdotaOQueOChromeTem()
        {
            _cenario.Interface.Protegido();
            _cenario.Interface.Audio.VolumeDoChrome = 25;
            await Presenter.TestarAsync(TipoBip.Final);

            Assert.Equal(25, _cenario.View.Volume);
            Assert.Equal(25, _cenario.Interface.Audio.AudioDoUltimoTeste.VolumeMusica);
        }

        [Fact]
        public async Task OsBotoesFicamDesabilitadosEnquantoToca()
        {
            TaskCompletionSource<bool> tocando = new TaskCompletionSource<bool>();
            _cenario.Interface.Audio.TesteEmAndamento = tocando.Task;
            Task teste = Presenter.TestarAsync(TipoBip.Final);
            Assert.Equal("Tocando... (desabilitado)", _cenario.View.BotoesDeTeste);

            tocando.SetResult(true);
            await teste;
            Assert.Equal("Testar som", _cenario.View.BotoesDeTeste);
        }

        [Fact]
        public async Task FalhaNoTesteEInformadaMenosQuandoOProgramaFoiDesligado()
        {
            _cenario.Interface.Audio.FalhaAoTestar = new OperationCanceledException();
            await Presenter.TestarAsync(TipoBip.Final);
            Assert.Empty(_cenario.Interface.Mensageiro.Mensagens);

            _cenario.Interface.Audio.FalhaAoTestar = new FileNotFoundException("x", @"C:\PadelAlarm\sons\bip-duplo.wav");
            await Presenter.TestarAsync(TipoBip.Final);
            Assert.Contains(
                @"""bip-duplo.wav"" não está na pasta", Assert.Single(_cenario.Interface.Mensageiro.Mensagens));
            Assert.Equal("Testar som", _cenario.View.BotoesDeTeste);
        }

        [Fact]
        public async Task SomNovoEntraNasListasEAvisa()
        {
            _cenario.Interface.Seletor.Arquivo = @"E:\sino.wav";
            await Presenter.AdicionarAsync();

            Assert.Contains("sino.wav", _cenario.View.SomFinal.Opcoes.Select(opcao => opcao.Texto));
            Assert.Contains("sino.wav", _cenario.View.SituacaoDoSom);
            Assert.Equal("Adicionar som", _cenario.View.BotaoDeAdicionar);
        }

        [Fact]
        public async Task DesistirDeEscolherOArquivoNaoFazNada()
        {
            await Presenter.AdicionarAsync();

            Assert.Equal(1, _cenario.Interface.Seletor.Aberturas);
            Assert.Null(_cenario.View.BotaoDeAdicionar);
            Assert.Empty(_cenario.Interface.CadastroDeSons.Acoes);
        }

        [Fact]
        public async Task SomRecusadoOuComFalhaMostraOMotivo()
        {
            _cenario.Interface.Seletor.Arquivo = @"E:\longo.wav";
            _cenario.Interface.CadastroDeSons.Recusa =
                ResultadoDoCadastroDeSom.Recusado(MotivoDaRecusaDeSom.DuracaoAcimaDoLimite, "Tem 40 segundos.");
            await Presenter.AdicionarAsync();
            Assert.Equal("Tem 40 segundos.", _cenario.Interface.Mensageiro.Mensagens.Last());
            Assert.Empty(_cenario.View.SituacaoDoSom);

            _cenario.Interface.CadastroDeSons.CopiaEmAndamento =
                Task.FromException(new InvalidOperationException("disco cheio"));
            await Presenter.AdicionarAsync();
            Assert.Contains("disco cheio", _cenario.Interface.Mensageiro.Mensagens.Last());
            Assert.Equal("Adicionar som", _cenario.View.BotaoDeAdicionar);
        }

        [Theory]
        [InlineData(0, AcaoParaNomeExistente.Renomear)]
        [InlineData(1, AcaoParaNomeExistente.Substituir)]
        [InlineData(null, null)]
        public async Task NomeRepetidoPerguntaOQueFazer(int? escolha, AcaoParaNomeExistente? esperada)
        {
            _cenario.Interface.Seletor.Arquivo = @"E:\bip-duplo.wav";
            _cenario.Interface.Mensageiro.Escolha = escolha;
            await Presenter.AdicionarAsync();

            Assert.Equal(
                new[] { AcaoParaNomeExistente.Perguntar }.Concat(
                    esperada.HasValue ? new[] { esperada.Value } : Array.Empty<AcaoParaNomeExistente>()),
                _cenario.Interface.CadastroDeSons.Acoes);
            Assert.Equal("Adicionar som", _cenario.View.BotaoDeAdicionar);
        }

        [Fact]
        public async Task ComAJanelaFechadaNoMeioNadaMaisEMostrado()
        {
            TaskCompletionSource<bool> andamento = new TaskCompletionSource<bool>();
            _cenario.Interface.Audio.TesteEmAndamento = andamento.Task;
            _cenario.Interface.CadastroDeSons.CopiaEmAndamento = andamento.Task;
            _cenario.Interface.Seletor.Arquivo = @"E:\bip-duplo.wav";
            Task teste = Presenter.TestarAsync(TipoBip.Final);
            Task copia = Presenter.AdicionarAsync();
            _cenario.View.Descartada = true;
            andamento.SetException(new InvalidOperationException("x"));
            await teste;
            await copia;

            Assert.Empty(_cenario.Interface.Mensageiro.Mensagens);
            Assert.EndsWith("(desabilitado)", _cenario.View.BotoesDeTeste);
            Assert.EndsWith("(desabilitado)", _cenario.View.BotaoDeAdicionar);
        }

        /// <summary>O audio termina em outra thread; mexer na tela dali quebraria o WinForms.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void DepoisDaEsperaVoltaParaAThreadDaTela(bool adicionando)
        {
            SynchronizationContext anterior = SynchronizationContext.Current;
            using (ContextoDeTelaFalso contexto = new ContextoDeTelaFalso())
            {
                SynchronizationContext.SetSynchronizationContext(contexto);
                try
                {
                    TaskCompletionSource<bool> andamento = new TaskCompletionSource<bool>();
                    _cenario.Interface.Audio.TesteEmAndamento = andamento.Task;
                    _cenario.Interface.CadastroDeSons.CopiaEmAndamento = andamento.Task;
                    _cenario.Interface.Seletor.Arquivo = @"E:\sino.wav";
                    Task acao = adicionando ? Presenter.AdicionarAsync() : Presenter.TestarAsync(TipoBip.Final);

                    Thread audio = new Thread(() => andamento.SetResult(true));
                    audio.Start();
                    audio.Join();
                    contexto.ExecutarProximo();

                    Assert.True(acao.IsCompleted);
                    Assert.Equal(Environment.CurrentManagedThreadId, _cenario.View.ThreadDosBotoes);
                    Assert.Equal(
                        adicionando ? "Adicionar som" : "Testar som",
                        adicionando ? _cenario.View.BotaoDeAdicionar : _cenario.View.BotoesDeTeste);
                }
                finally
                {
                    SynchronizationContext.SetSynchronizationContext(anterior);
                }
            }
        }
    }
}
