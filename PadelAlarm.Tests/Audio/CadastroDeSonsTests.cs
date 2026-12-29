using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NAudio.Wave;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Infrastructure.Audio;
using Xunit;

namespace PadelAlarm.Tests.Audio
{
    /// <summary>So decodifica e copia arquivos em pasta temporaria: nada e tocado.</summary>
    public sealed class CadastroDeSonsTests : IDisposable
    {
        private const int DezMegabytes = 10 * 1024 * 1024;

        private static readonly WaveFormat Comum = new WaveFormat(8000, 16, 1);

        private readonly CenarioDeCadastro _cenario = new CenarioDeCadastro();

        public void Dispose()
        {
            _cenario.Dispose();
        }

        [Theory]
        [InlineData(8000, 8, 1)]
        [InlineData(8000, 16, 2)]
        [InlineData(44100, 16, 2)]
        [InlineData(48000, 8, 2)]
        [InlineData(48000, 16, 1)]
        public async Task WavDentroDosLimitesECopiadoIgualEApareceNaLista(int taxa, int bits, int canais)
        {
            string arquivo = CriarWav("Meu Som.wav", new WaveFormat(taxa, bits, canais), taxa);

            ResultadoDoCadastroDeSom resultado = await _cenario.Adicionar(arquivo);

            Assert.Equal(SituacaoDoCadastroDeSom.Adicionado, resultado.Situacao);
            Assert.Equal("Meu Som.wav", resultado.Nome);
            Assert.Null(resultado.Motivo);
            Assert.Equal(File.ReadAllBytes(arquivo), _cenario.LerSom("Meu Som.wav"));
            Assert.Equal(new[] { "Meu Som.wav" }, _cenario.ListarSons());
            _cenario.VerificarSemSobras();
        }

        [Fact]
        public async Task WavPcmComCabecalhoEstendidoEAceito()
        {
            await _cenario.VerificarAceito(CriarWav("estendido.wav", new WaveFormatExtensible(48000, 16, 2), 48000));
        }

        [Fact]
        public async Task CriaAPastaDeSonsQueNaoExiste()
        {
            Directory.Delete(_cenario.Pasta.Sons);

            await _cenario.VerificarAceito(CriarWav("som.wav", Comum, 8000));
        }

        [Fact]
        public async Task ExtensaoMaiusculaEAceita()
        {
            await _cenario.VerificarAceito(CriarWav("SOM.WAV", Comum, 8000));
        }

        [Fact]
        public async Task TrintaSegundosExatosPassamEUmaAmostraAMaisNao()
        {
            await _cenario.VerificarAceito(CriarWav("exato.wav", new WaveFormat(44100, 16, 1), 30 * 44100));

            ResultadoDoCadastroDeSom resultado = await _cenario.VerificarRecusa(
                CriarWav("passou.wav", new WaveFormat(44100, 16, 1), (30 * 44100) + 1),
                MotivoDaRecusaDeSom.DuracaoAcimaDoLimite);
            Assert.Contains("tem 30,1 segundos e o limite é 30 segundos", resultado.Mensagem);
        }

        [Fact]
        public async Task DezMegabytesExatosPassamEUmByteAMaisNao()
        {
            await _cenario.VerificarAceito(CriarWavComTamanho("exato.wav", DezMegabytes));

            ResultadoDoCadastroDeSom resultado = await _cenario.VerificarRecusa(
                CriarWavComTamanho("passou.wav", DezMegabytes + 1),
                MotivoDaRecusaDeSom.TamanhoAcimaDoLimite);
            Assert.Contains("tem 10,1 MB e o limite é 10 MB", resultado.Mensagem);
        }

        [Theory]
        [InlineData(7999)]
        [InlineData(48001)]
        public async Task TaxaForaDoLimiteERecusada(int taxa)
        {
            ResultadoDoCadastroDeSom resultado = await _cenario.VerificarRecusa(
                CriarWav("taxa.wav", new WaveFormat(taxa, 16, 1), 1000), MotivoDaRecusaDeSom.TaxaForaDoLimite);
            Assert.Contains(taxa + " Hz", resultado.Mensagem);
        }

        [Fact]
        public async Task BitsCanaisECodificacaoTemCadaUmASuaRecusa()
        {
            await _cenario.VerificarRecusa(
                CriarWav("24.wav", new WaveFormat(44100, 24, 2), 1000), MotivoDaRecusaDeSom.BitsNaoAceitos);
            await _cenario.VerificarRecusa(
                CriarWav("3.wav", new WaveFormat(44100, 16, 3), 1000), MotivoDaRecusaDeSom.CanaisNaoAceitos);
            await _cenario.VerificarRecusa(
                CriarWav("float.wav", WaveFormat.CreateIeeeFloatWaveFormat(44100, 2), 1000),
                MotivoDaRecusaDeSom.CodificacaoNaoAceita);
            await _cenario.VerificarRecusa(
                CriarWav("float estendido.wav", new WaveFormatExtensible(44100, 32, 2), 1000),
                MotivoDaRecusaDeSom.CodificacaoNaoAceita);
            await _cenario.VerificarRecusa(
                CriarWav("alaw.wav", WaveFormat.CreateALawFormat(8000, 1), 1000),
                MotivoDaRecusaDeSom.CodificacaoNaoAceita);
        }

        [Fact]
        public async Task ArquivoAusenteOuDeOutroTipoERecusado()
        {
            await _cenario.VerificarRecusa(
                Path.Combine(_cenario.Origem, "sumiu.wav"), MotivoDaRecusaDeSom.ArquivoNaoEncontrado);
            await _cenario.VerificarRecusa(null, MotivoDaRecusaDeSom.ArquivoNaoEncontrado);
            await _cenario.VerificarRecusa("nome|invalido.wav", MotivoDaRecusaDeSom.ArquivoNaoEncontrado);
            await _cenario.VerificarRecusa(
                _cenario.Gravar("musica.ogg", new byte[100]), MotivoDaRecusaDeSom.ExtensaoNaoAceita);
            await _cenario.VerificarRecusa(
                _cenario.Gravar("semextensao", new byte[100]), MotivoDaRecusaDeSom.ExtensaoNaoAceita);
        }

        [Fact]
        public async Task ArquivoVazioERecusado()
        {
            await _cenario.VerificarRecusa(_cenario.Gravar("zero.wav", Array.Empty<byte>()), MotivoDaRecusaDeSom.ArquivoVazio);
            await _cenario.VerificarRecusa(CriarWav("sem amostras.wav", Comum, 0), MotivoDaRecusaDeSom.ArquivoVazio);
        }

        [Fact]
        public async Task ArquivoRenomeadoERecusado()
        {
            await _cenario.VerificarRecusa(
                _cenario.Gravar("foto.wav", Enumerable.Range(0, 5000).Select(numero => (byte)numero).ToArray()),
                MotivoDaRecusaDeSom.ConteudoNaoCorrespondeAExtensao);
            await _cenario.VerificarRecusa(
                _cenario.Gravar("curto.wav", new byte[] { 82, 73, 70 }),
                MotivoDaRecusaDeSom.ConteudoNaoCorrespondeAExtensao);
        }

        [Theory]
        [InlineData(14)]
        [InlineData(30)]
        [InlineData(4000)]
        [InlineData(16043)]
        public async Task WavCortadoNoMeioERecusado(int bytesQueSobraram)
        {
            byte[] inteiro = File.ReadAllBytes(CriarWav("inteiro.wav", Comum, 8000));

            await _cenario.VerificarRecusa(
                _cenario.Gravar("cortado.wav", inteiro.Take(bytesQueSobraram).ToArray()),
                MotivoDaRecusaDeSom.ArquivoCorrompido);
        }

        [Fact]
        public async Task NomeExistentePerguntaSemTocarNoSomAnterior()
        {
            byte[] anterior = File.ReadAllBytes(_cenario.Pasta.CriarWav("Bip.wav", Comum, 1));
            _cenario.Pasta.CriarWav("bip (2).wav", Comum, 1);

            ResultadoDoCadastroDeSom resultado = await _cenario.Adicionar(CriarWav("bip.wav", Comum, 4000));

            Assert.Equal(SituacaoDoCadastroDeSom.NomeJaExiste, resultado.Situacao);
            Assert.Equal("Bip.wav", resultado.Nome);
            Assert.Equal("bip (3).wav", resultado.NomeSugerido);
            Assert.Contains("bip (3).wav", resultado.Mensagem);
            Assert.Equal(anterior, _cenario.LerSom("Bip.wav"));
            Assert.Equal(2, _cenario.ListarSons().Length);
            _cenario.VerificarSemSobras();
        }

        [Fact]
        public async Task SubstituirTrocaOConteudoEMantemONomeQueASelecaoUsa()
        {
            _cenario.Pasta.CriarWav("Bip.wav", Comum, 1);
            string novo = CriarWav("bip.wav", Comum, 4000);

            ResultadoDoCadastroDeSom resultado = await _cenario.Adicionar(novo, AcaoParaNomeExistente.Substituir);

            Assert.Equal(SituacaoDoCadastroDeSom.Adicionado, resultado.Situacao);
            Assert.Equal("Bip.wav", resultado.Nome);
            Assert.Equal(new[] { "Bip.wav" }, _cenario.ListarSons());
            Assert.Equal(File.ReadAllBytes(novo), _cenario.LerSom("Bip.wav"));
            _cenario.VerificarSemSobras();
        }

        [Fact]
        public async Task RenomearGuardaOsDois()
        {
            byte[] anterior = File.ReadAllBytes(_cenario.Pasta.CriarWav("bip.wav", Comum, 1));
            string novo = CriarWav("bip.wav", Comum, 4000);

            ResultadoDoCadastroDeSom resultado = await _cenario.Adicionar(novo, AcaoParaNomeExistente.Renomear);

            Assert.Equal("bip (2).wav", resultado.Nome);
            Assert.Equal(anterior, _cenario.LerSom("bip.wav"));
            Assert.Equal(File.ReadAllBytes(novo), _cenario.LerSom("bip (2).wav"));
        }

        [Fact]
        public async Task ArquivoInvalidoNaoSubstituiOSomAnterior()
        {
            byte[] anterior = File.ReadAllBytes(_cenario.Pasta.CriarWav("bip.wav", Comum, 1));

            ResultadoDoCadastroDeSom resultado = await _cenario.Adicionar(
                _cenario.Gravar("bip.wav", new byte[500]), AcaoParaNomeExistente.Substituir);

            Assert.Equal(SituacaoDoCadastroDeSom.Recusado, resultado.Situacao);
            Assert.Equal(anterior, _cenario.LerSom("bip.wav"));
            _cenario.VerificarSemSobras();
        }

        [Fact]
        public async Task SomTocandoNaoESubstituidoEContinuaInteiro()
        {
            string emUso = _cenario.Pasta.CriarWav("bip.wav", Comum, 1);
            byte[] anterior = File.ReadAllBytes(emUso);
            string novo = CriarWav("bip.wav", Comum, 4000);

            using (new FonteDeSom(emUso))
            {
                ResultadoDoCadastroDeSom recusado = await _cenario.Adicionar(novo, AcaoParaNomeExistente.Substituir);

                Assert.Equal(MotivoDaRecusaDeSom.SomEmUso, recusado.Motivo);
                Assert.Equal(anterior, _cenario.LerSom("bip.wav"));
                _cenario.VerificarSemSobras();
            }

            ResultadoDoCadastroDeSom depois = await _cenario.Adicionar(novo, AcaoParaNomeExistente.Substituir);
            Assert.Equal(SituacaoDoCadastroDeSom.Adicionado, depois.Situacao);
        }

        [Fact]
        public async Task SomAnteriorProtegidoContraGravacaoContinuaInteiro()
        {
            string protegido = _cenario.Pasta.CriarWav("bip.wav", Comum, 1);
            byte[] anterior = File.ReadAllBytes(protegido);
            File.SetAttributes(protegido, FileAttributes.ReadOnly);
            try
            {
                ResultadoDoCadastroDeSom resultado = await _cenario.Adicionar(
                    CriarWav("bip.wav", Comum, 4000), AcaoParaNomeExistente.Substituir);

                Assert.Equal(MotivoDaRecusaDeSom.FalhaDeAcesso, resultado.Motivo);
                Assert.Equal(anterior, _cenario.LerSom("bip.wav"));
            }
            finally
            {
                File.SetAttributes(protegido, FileAttributes.Normal);
            }
        }

        [Fact]
        public async Task OrigemAbertaParaGravacaoEmOutroProgramaERecusada()
        {
            string arquivo = CriarWav("som.wav", Comum, 8000);
            using (new FileStream(arquivo, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
            {
                await _cenario.VerificarRecusa(arquivo, MotivoDaRecusaDeSom.FalhaDeAcesso);
            }
        }

        [Theory]
        [InlineData(AcaoParaNomeExistente.Perguntar)]
        [InlineData(AcaoParaNomeExistente.Substituir)]
        [InlineData(AcaoParaNomeExistente.Renomear)]
        public async Task EscolherUmArquivoQueJaEstaNaPastaDeSonsNaoMudaNada(AcaoParaNomeExistente acao)
        {
            byte[] conteudo = File.ReadAllBytes(_cenario.Pasta.CriarWav("Bip.wav", Comum, 1));

            ResultadoDoCadastroDeSom resultado = await _cenario.Adicionar(
                Path.Combine(_cenario.Pasta.Sons, "..", "sons", "BIP.wav"), acao);

            Assert.Equal(SituacaoDoCadastroDeSom.Adicionado, resultado.Situacao);
            Assert.Equal("Bip.wav", resultado.Nome);
            Assert.Equal(conteudo, _cenario.LerSom("Bip.wav"));
            Assert.Equal(new[] { "Bip.wav" }, _cenario.ListarSons());
        }

        [Fact]
        public async Task CopiaPelaMetadeDeUmaQuedaDeEnergiaEApagada()
        {
            string entrada = Path.Combine(_cenario.Pasta.Sons, ".entrada");
            Directory.CreateDirectory(entrada);
            File.WriteAllText(Path.Combine(entrada, "copia-antiga.wav"), "metade");

            await _cenario.VerificarAceito(CriarWav("som.wav", Comum, 8000));

            _cenario.VerificarSemSobras();
        }

        [Fact]
        public async Task SomAdicionadoChegaAoReprodutorDoBip()
        {
            ReprodutorFalso reprodutor = new ReprodutorFalso();
            using (AudioService audio = _cenario.CriarAudio(reprodutor))
            {
                ResultadoDoCadastroDeSom resultado = await _cenario.Adicionar(CriarWav("som.wav", Comum, 8000));

                await audio.TocarBipAsync(resultado.Nome, new ConfiguracaoDeAudio(60), default);

                Assert.Single(reprodutor.Dispositivos);
            }
        }

        private string CriarWav(string nome, WaveFormat formato, int quadros)
        {
            string arquivo = Path.Combine(_cenario.Origem, nome);
            using (WaveFileWriter escritor = new WaveFileWriter(arquivo, formato))
            {
                byte[] dados = new byte[quadros * formato.BlockAlign];
                escritor.Write(dados, 0, dados.Length);
            }

            return arquivo;
        }

        /// <summary>Som curto e valido, completado com um bloco extra que os leitores de WAV devem ignorar.</summary>
        private string CriarWavComTamanho(string nome, int tamanho)
        {
            byte[] som = File.ReadAllBytes(CriarWav(nome, Comum, 8000));
            byte[] completo = new byte[tamanho];
            som.CopyTo(completo, 0);
            new byte[] { (byte)'j', (byte)'u', (byte)'n', (byte)'k' }.CopyTo(completo, som.Length);
            BitConverter.GetBytes(tamanho - som.Length - 8).CopyTo(completo, som.Length + 4);
            BitConverter.GetBytes(tamanho - 8).CopyTo(completo, 4);
            return _cenario.Gravar(nome, completo);
        }
    }
}
