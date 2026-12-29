using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NAudio.MediaFoundation;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using PadelAlarm.Core.Application;
using PadelAlarm.Infrastructure.Audio;
using Xunit;

namespace PadelAlarm.Tests.Audio
{
    /// <summary>
    /// Os MP3 sao montados quadro a quadro: cabecalho MPEG-1 Layer III valido e dados zerados, que decodificam como
    /// silencio. So decodifica para a memoria: nada e tocado.
    /// </summary>
    public sealed class CadastroDeMp3Tests : IDisposable
    {
        // 128 kbps em 48 kHz: 384 bytes e 1152 amostras por quadro, logo 1250 quadros sao 30 s exatos.
        private const int BytesPorQuadro = 384;
        private const int QuadrosEmTrintaSegundos = 1250;

        // Meio segundo de tolerancia: 1270 quadros sao 30,48 s e 1272 sao 30,53 s. O 1271 fica de fora porque o
        // decodificador descarta alguns milissegundos no comeco, e ele cai em cima do limite.
        private const int QuadrosNoLimiteDaTolerancia = 1270;

        private readonly CenarioDeCadastro _cenario = new CenarioDeCadastro();

        public void Dispose()
        {
            _cenario.Dispose();
        }

        [Fact]
        public async Task Mp3ValidoECopiadoApareceNaListaEDecodificaPeloCaminhoDoBip()
        {
            await _cenario.VerificarAceito(CriarMp3("sino.mp3", 100));

            Assert.Equal(new[] { "sino.mp3" }, _cenario.ListarSons());
            using (FonteDeSom fonte = new FonteDeSom(Path.Combine(_cenario.Pasta.Sons, "sino.mp3")))
            {
                IWaveProvider provedor = fonte.CriarProvedor(WaveFormat.CreateIeeeFloatWaveFormat(44100, 2));
                byte[] dados = new byte[provedor.WaveFormat.AverageBytesPerSecond];
                Assert.True(provedor.Read(dados, 0, dados.Length) > 0);
            }
        }

        [Fact]
        public async Task TrintaSegundosEMeioPassamEDoisQuadrosAMaisNao()
        {
            await _cenario.VerificarAceito(CriarMp3("exato.mp3", QuadrosNoLimiteDaTolerancia));

            ResultadoDoCadastroDeSom resultado = await _cenario.VerificarRecusa(
                CriarMp3("passou.mp3", QuadrosNoLimiteDaTolerancia + 2), MotivoDaRecusaDeSom.DuracaoAcimaDoLimite);
            Assert.Contains("mais de 30 segundos", resultado.Mensagem);
        }

        [Fact]
        public async Task EtiquetasDeProgramasDeMusicaSaoAceitas()
        {
            byte[] inicio = Encoding.ASCII.GetBytes("ID3\u0003\0\0\0\0\0\u000a").Concat(new byte[10]).ToArray();
            byte[] fim = Encoding.ASCII.GetBytes("TAG").Concat(new byte[125]).ToArray();

            await _cenario.VerificarAceito(
                _cenario.Gravar("etiquetas.mp3", inicio.Concat(CriarQuadros(50)).Concat(fim).ToArray()));
        }

        [Fact]
        public async Task ArquivoRenomeadoParaMp3ERecusado()
        {
            string wav = _cenario.Pasta.CriarWav("som.wav", new WaveFormat(44100, 16, 2), 1);

            await _cenario.VerificarRecusa(
                _cenario.Gravar("wav.mp3", File.ReadAllBytes(wav)),
                MotivoDaRecusaDeSom.ConteudoNaoCorrespondeAExtensao);
            await _cenario.VerificarRecusa(
                _cenario.Gravar("texto.mp3", Encoding.ASCII.GetBytes("isto nao e audio")),
                MotivoDaRecusaDeSom.ConteudoNaoCorrespondeAExtensao);
            await _cenario.VerificarRecusa(
                _cenario.Gravar("mp3.wav", CriarQuadros(50)), MotivoDaRecusaDeSom.ConteudoNaoCorrespondeAExtensao);
        }

        [Fact]
        public async Task Mp3VazioCortadoOuEstragadoNoMeioERecusado()
        {
            await _cenario.VerificarRecusa(
                _cenario.Gravar("vazio.mp3", Array.Empty<byte>()), MotivoDaRecusaDeSom.ArquivoVazio);

            byte[] cortado = CriarQuadros(50).Take((50 * BytesPorQuadro) - 100).ToArray();
            await _cenario.VerificarRecusa(
                _cenario.Gravar("cortado.mp3", cortado), MotivoDaRecusaDeSom.ArquivoCorrompido);

            byte[] estragado = CriarQuadros(50);
            for (int indice = 20 * BytesPorQuadro; indice < 22 * BytesPorQuadro; indice++)
            {
                estragado[indice] = 0x55;
            }

            await _cenario.VerificarRecusa(
                _cenario.Gravar("estragado.mp3", estragado), MotivoDaRecusaDeSom.ArquivoCorrompido);
        }

        [Fact]
        public async Task Mp3AcimaDeDezMegabytesERecusado()
        {
            await _cenario.VerificarRecusa(
                _cenario.Gravar("grande.mp3", new byte[(10 * 1024 * 1024) + 1]),
                MotivoDaRecusaDeSom.TamanhoAcimaDoLimite);
        }

        [Fact]
        public async Task Mp3DeDezMegabytesExatosPassa()
        {
            // So a etiqueta do comeco, onde vai a capa do disco, faz um som curto pesar tanto.
            byte[] quadros = CriarQuadros(50);
            int capa = (10 * 1024 * 1024) - 10 - quadros.Length;
            byte[] etiqueta = Encoding.ASCII.GetBytes("ID3\u0003\0\0")
                .Concat(new[] { 21, 14, 7, 0 }.Select(deslocamento => (byte)((capa >> deslocamento) & 0x7F)))
                .ToArray();

            await _cenario.VerificarAceito(
                _cenario.Gravar("exato.mp3", etiqueta.Concat(new byte[capa]).Concat(quadros).ToArray()));
        }

        [Fact]
        public async Task Mp3CortadoEntreDoisQuadrosERecusadoPelaContagemDoCabecalho()
        {
            await _cenario.VerificarAceito(_cenario.Gravar("inteiro.mp3", CriarQuadrosComContagem(50, 50)));

            await _cenario.VerificarRecusa(
                _cenario.Gravar("cortado.mp3", CriarQuadrosComContagem(50, 40)),
                MotivoDaRecusaDeSom.ArquivoCorrompido);
        }

        [Fact]
        public async Task NomeRepetidoEmMp3PerguntaERenomeiaMasWavDeMesmoNomeNaoConta()
        {
            _cenario.Pasta.CriarWav("sino.wav", new WaveFormat(8000, 16, 1), 1);
            await _cenario.VerificarAceito(CriarMp3("sino.mp3", 50));
            string novo = CriarMp3("sino.mp3", 80);

            ResultadoDoCadastroDeSom pergunta = await _cenario.Adicionar(novo);
            Assert.Equal(SituacaoDoCadastroDeSom.NomeJaExiste, pergunta.Situacao);
            Assert.Equal("sino (2).mp3", pergunta.NomeSugerido);

            ResultadoDoCadastroDeSom renomeado = await _cenario.Adicionar(novo, AcaoParaNomeExistente.Renomear);
            Assert.Equal("sino (2).mp3", renomeado.Nome);
            Assert.Equal(CriarQuadros(50), _cenario.LerSom("sino.mp3"));
            Assert.Equal(File.ReadAllBytes(novo), _cenario.LerSom("sino (2).mp3"));
            Assert.Equal(3, _cenario.ListarSons().Length);
        }

        [Fact]
        public async Task Mp3TocandoNaoESubstituidoEVaiAteOFim()
        {
            await _cenario.VerificarAceito(CriarMp3("sino.mp3", QuadrosEmTrintaSegundos));
            string novo = CriarMp3("sino.mp3", 80);

            // Em MTA, como no bip: o leitor do Media Foundation nao pode mudar de apartamento.
            await Task.Run(() =>
            {
                using (FonteDeSom tocando = new FonteDeSom(Path.Combine(_cenario.Pasta.Sons, "sino.mp3")))
                {
                    ResultadoDoCadastroDeSom resultado =
                        _cenario.Adicionar(novo, AcaoParaNomeExistente.Substituir).GetAwaiter().GetResult();

                    Assert.Equal(MotivoDaRecusaDeSom.SomEmUso, resultado.Motivo);
                    Assert.InRange(tocando.DecodificarAte(TimeSpan.FromMinutes(1)).TotalSeconds, 29.8, 30.2);
                }
            });

            ResultadoDoCadastroDeSom depois = await _cenario.Adicionar(novo, AcaoParaNomeExistente.Substituir);
            Assert.True(depois.Situacao == SituacaoDoCadastroDeSom.Adicionado, depois.Mensagem);
            Assert.Equal(File.ReadAllBytes(novo), _cenario.LerSom("sino.mp3"));
        }

        /// <summary>Usa o codificador do Windows 8 em diante; so a maquina de desenvolvimento precisa dele.</summary>
        [Fact]
        public async Task Mp3ComSomDeVerdadeDecodificaComVolume()
        {
            string arquivo = Path.Combine(_cenario.Origem, "tom.mp3");
            await Task.Run(() =>
            {
                MediaFoundationApi.Startup();
                IWaveProvider tom = new SignalGenerator(44100, 2) { Frequency = 880, Gain = 0.3 }
                    .Take(TimeSpan.FromSeconds(1))
                    .ToWaveProvider16();
                MediaFoundationEncoder.EncodeToMp3(tom, arquivo);
            });

            await _cenario.VerificarAceito(arquivo);

            float pico = await Task.Run(() =>
            {
                using (FonteDeSom fonte = new FonteDeSom(Path.Combine(_cenario.Pasta.Sons, "tom.mp3")))
                {
                    float[] amostras = new float[44100];
                    int lidas = fonte.CriarProvedor(WaveFormat.CreateIeeeFloatWaveFormat(44100, 2))
                        .ToSampleProvider()
                        .Read(amostras, 0, amostras.Length);
                    return amostras.Take(lidas).Max();
                }
            });
            Assert.InRange(pico, 0.2f, 0.4f);
        }

        /// <summary>Tambem usa o codificador do Windows 8 em diante.</summary>
        [Fact]
        public async Task SomDeTrintaSegundosExatosExportadoParaMp3EAceito()
        {
            string arquivo = Path.Combine(_cenario.Origem, "trinta.mp3");
            await Task.Run(() =>
            {
                MediaFoundationApi.Startup();
                IWaveProvider tom = new SignalGenerator(44100, 2) { Frequency = 880, Gain = 0.3 }
                    .Take(TimeSpan.FromSeconds(30))
                    .ToWaveProvider16();
                MediaFoundationEncoder.EncodeToMp3(tom, arquivo);
            });

            await _cenario.VerificarAceito(arquivo);
        }

        [Fact]
        public void ChamadaDaThreadDaTelaFunciona()
        {
            string arquivo = CriarMp3("sino.mp3", 50);
            ResultadoDoCadastroDeSom resultado = null;
            Thread tela = new Thread(() => resultado = _cenario.Adicionar(arquivo).GetAwaiter().GetResult());
            tela.SetApartmentState(ApartmentState.STA);
            tela.Start();
            tela.Join();

            Assert.True(resultado.Situacao == SituacaoDoCadastroDeSom.Adicionado, resultado.Mensagem);
        }

        [Fact]
        public void SoFaltaDeMediaFoundationContaComoWindowsSemMp3()
        {
            Assert.True(SuporteAMp3.Falta(new DllNotFoundException()));
            Assert.True(SuporteAMp3.Falta(new NotImplementedException()));
            Assert.True(SuporteAMp3.Falta(new COMException(null, unchecked((int)0x80004001))));
            Assert.True(SuporteAMp3.Falta(new COMException(null, unchecked((int)0xC00D5212))));
            Assert.False(SuporteAMp3.Falta(new COMException(null, MediaFoundationErrors.MF_E_INVALIDMEDIATYPE)));
            Assert.False(SuporteAMp3.Falta(new COMException(null, unchecked((int)0xC00D36C4))));
            Assert.False(SuporteAMp3.Falta(new IOException()));
        }

        private string CriarMp3(string nome, int quadros)
        {
            return _cenario.Gravar(nome, CriarQuadros(quadros));
        }

        /// <summary>O primeiro quadro, sem som, diz quantos quadros o arquivo deveria ter.</summary>
        private static byte[] CriarQuadrosComContagem(int prometidos, int presentes)
        {
            const int PosicaoDaContagem = 36;
            byte[] quadros = CriarQuadros(presentes + 1);
            Encoding.ASCII.GetBytes("Info\0\0\0\u0001").CopyTo(quadros, PosicaoDaContagem);
            quadros[PosicaoDaContagem + 11] = (byte)prometidos;
            return quadros;
        }

        private static byte[] CriarQuadros(int quantidade)
        {
            List<byte> dados = new List<byte>(quantidade * BytesPorQuadro);
            for (int indice = 0; indice < quantidade; indice++)
            {
                dados.AddRange(new byte[] { 0xFF, 0xFB, 0x94, 0x00 });
                dados.AddRange(new byte[BytesPorQuadro - 4]);
            }

            return dados.ToArray();
        }
    }
}
