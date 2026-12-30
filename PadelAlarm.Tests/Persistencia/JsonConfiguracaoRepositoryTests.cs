using System;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Startup;
using PadelAlarm.Infrastructure.Storage;
using Xunit;

namespace PadelAlarm.Tests.Persistencia
{
    public sealed class JsonConfiguracaoRepositoryTests : IDisposable
    {
        private const string DoisHorarios = @"[
            { ""id"": 1, ""inicio"": ""06:00"", ""fim"": ""07:15"", ""dias"": { ""segunda"": {} } },
            { ""id"": 2, ""inicio"": ""07:15"", ""fim"": ""08:30"", ""dias"": {} } ]";

        private readonly PastaTemporaria _pasta = new PastaTemporaria();
        private readonly RegistroDeBipsFalso _registro = new RegistroDeBipsFalso();

        public void Dispose()
        {
            _pasta.Dispose();
        }

        [Fact]
        public void RoundTripPreservaTudo()
        {
            DateTime expiraEm = new DateTime(2027, 1, 6, 0, 50, 0, DateTimeKind.Local);
            ConfiguracaoDoApp original = new ConfiguracaoDoApp(
                new ConfiguracaoBip(false, true, 7, "apito-início.wav", "gongo.wav"),
                new GradeSemanal(
                    new[]
                    {
                        new Horario(3, TimeSpan.FromHours(6), new TimeSpan(7, 15, 0), false, 5),
                        new Horario(1, new TimeSpan(23, 30, 0), new TimeSpan(0, 45, 0))
                    },
                    new[]
                    {
                        new CelulaGrade(3, DiaDaSemana.Segunda, false, null, true),
                        new CelulaGrade(3, DiaDaSemana.Domingo),
                        new CelulaGrade(1, DiaDaSemana.Terca, null, false, false, expiraEm),
                        new CelulaGrade(1, DiaDaSemana.Sabado, null, null, true)
                    }),
                new ConfiguracaoDeAudio(35, "{0.0.0.00000000}.{musica}", "{0.0.0.00000000}.{bip}"));

            CriarRepository().Salvar(original);
            ConfiguracaoDoApp lida = CriarRepository().Carregar();

            Assert.False(lida.PadraoGlobal.PreFinalLigado);
            Assert.True(lida.PadraoGlobal.FinalLigado);
            Assert.Equal(7, lida.PadraoGlobal.MinutosPreFinal);
            Assert.Equal("apito-início.wav", lida.PadraoGlobal.SomPreFinal);
            Assert.Equal("gongo.wav", lida.PadraoGlobal.SomFinal);
            Assert.Equal(35, lida.Audio.VolumeMusica);
            Assert.Equal("{0.0.0.00000000}.{musica}", lida.Audio.DispositivoMusicaId);
            Assert.Equal("{0.0.0.00000000}.{bip}", lida.Audio.DispositivoBipId);
            Assert.Equal(original.Grade.Horarios.Select(Descrever), lida.Grade.Horarios.Select(Descrever));
            Assert.Equal(original.Grade.Celulas.Select(Descrever), lida.Grade.Celulas.Select(Descrever));
            Assert.Equal(expiraEm, lida.Grade.ObterCelula(1, DiaDaSemana.Terca).ExpiraEm);
            Assert.Empty(_registro.Falhas);
        }

        [Fact]
        public void ArquivoGravadoELegivel()
        {
            CriarRepository().Salvar(new ConfiguracaoDoApp().ComGrade(new GradeSemanal(
                new[] { new Horario(1, TimeSpan.FromHours(6), new TimeSpan(7, 15, 0)) },
                new[] { new CelulaGrade(1, DiaDaSemana.Segunda, false, null, false, new DateTime(2027, 1, 5)) })));

            string texto = File.ReadAllText(_pasta.Config);

            Assert.Contains("\r\n  \"versaoDoEsquema\": 3,\r\n", texto);
            Assert.Contains("\"inicio\": \"06:00\"", texto);
            Assert.Contains("\"segunda\": {", texto);
            Assert.Contains("\"expiraEm\": \"2027-01-05 00:00:00\"", texto);
            Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, File.ReadAllBytes(_pasta.Config).Take(3));
        }

        [Fact]
        public void ArquivoAusenteECriadoComPadroes()
        {
            ConfiguracaoDoApp configuracao = CriarRepository().Carregar();

            Assert.Empty(configuracao.Grade.Horarios);
            Assert.Equal(ConfiguracaoBip.MinutosPreFinalPadrao, configuracao.PadraoGlobal.MinutosPreFinal);
            Assert.True(File.Exists(_pasta.Config));
            Assert.True(configuracao.Audio.VolumeConhecido);
            Assert.Contains("\"volumeMusica\": 100", File.ReadAllText(_pasta.Config));
            Assert.Empty(_registro.Falhas);
        }

        [Theory]
        [InlineData("config.json.bak")]
        [InlineData("config.json.bak.1")]
        [InlineData("config.v2.bak.json")]
        [InlineData("config.antes-de-atualizar-1.json")]
        public void ArquivoAusenteComCopiaAvisaENaoInventaOVolume(string copia)
        {
            string caminhoDaCopia = Path.Combine(_pasta.Caminho, copia);
            File.WriteAllText(caminhoDaCopia, "copia");

            // O aviso sobrevive a reabrir o app, e a copia nunca e restaurada sozinha.
            for (int abertura = 0; abertura < 2; abertura++)
            {
                JsonConfiguracaoRepository repository = CriarRepository();
                ConfiguracaoDoApp configuracao = repository.Carregar();

                Assert.Empty(configuracao.Grade.Horarios);
                Assert.False(configuracao.Audio.VolumeConhecido);
                Assert.Contains(caminhoDaCopia, repository.AvisoDeLeitura);
                Assert.DoesNotContain("volumeMusica", File.ReadAllText(_pasta.Config));
            }

            Assert.Contains(caminhoDaCopia, Assert.Single(_registro.Falhas));
            Assert.Equal("copia", File.ReadAllText(caminhoDaCopia));
        }

        [Fact]
        public void ArquivoAusenteApontaACopiaMaisNova()
        {
            string nova = Path.Combine(_pasta.Caminho, "config.antes-de-atualizar-2.json");
            foreach (string nome in new[] { "config.antes-de-atualizar-1.json", "config.json.bak", "config.v2.bak.json" })
            {
                string antiga = Path.Combine(_pasta.Caminho, nome);
                File.WriteAllText(antiga, "antiga");
                File.SetLastWriteTimeUtc(antiga, DateTime.UtcNow.AddDays(-1));
            }

            File.WriteAllText(nova, "nova");
            JsonConfiguracaoRepository repository = CriarRepository();
            repository.Carregar();

            Assert.Contains(nova, repository.AvisoDeLeitura);
        }

        /// <summary>Com o disco cheio, renomear funciona e gravar nao. Uma pasta com o nome do temporario imita isso.</summary>
        [Fact]
        public void GravacaoQueFalhaNaoTiraOOriginalDoLugar()
        {
            string conteudo = CriarJson(DoisHorarios);
            File.WriteAllText(_pasta.Config, conteudo);
            JsonConfiguracaoRepository repository = CriarRepository();
            using (File.Open(_pasta.Config, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                repository.Carregar();
            }

            Directory.CreateDirectory(_pasta.Config + ".tmp");
            Assert.ThrowsAny<Exception>(() => repository.Salvar(new ConfiguracaoDoApp()));

            Assert.Equal(conteudo, File.ReadAllText(_pasta.Config));
            Assert.False(File.Exists(_pasta.Config + ".bak"));
            Assert.Equal(2, CriarRepository().Carregar().Grade.Horarios.Count);

            Directory.Delete(_pasta.Config + ".tmp");
            repository.Salvar(new ConfiguracaoDoApp());
            Assert.Equal(conteudo, File.ReadAllText(_pasta.Config + ".bak"));
        }

        [Fact]
        public void PrimeiraInstalacaoNaoTemAviso()
        {
            for (int abertura = 0; abertura < 2; abertura++)
            {
                JsonConfiguracaoRepository repository = CriarRepository();
                Assert.True(repository.Carregar().Audio.VolumeConhecido);
                Assert.Null(repository.AvisoDeLeitura);
            }

            Assert.Empty(_registro.Falhas);
        }

        [Fact]
        public void PastaAusenteECriada()
        {
            CaminhosDoApp caminhos = new CaminhosDoApp(Path.Combine(_pasta.Caminho, "nova"));

            new JsonConfiguracaoRepository(caminhos, _registro).Carregar();

            Assert.True(File.Exists(caminhos.ArquivoDeConfiguracao));
        }

        [Theory]
        [InlineData("")]
        [InlineData("\0\0\0\0")]
        [InlineData("{ \"versao\": 1, \"padraoGlobal\": {")]
        [InlineData("{}")]
        [InlineData("[]")]
        [InlineData("null")]
        public void ArquivoCorrompidoViraBakEComecaLimpo(string conteudo)
        {
            VerificarPreservado(conteudo);
        }

        [Theory]
        [InlineData("[{ \"id\": 1, \"inicio\": \"06:00\", \"fim\": \"07:15\", \"dias\": {} }, { \"id\": 2, \"inicio\": \"07:00\", \"fim\": \"08:00\", \"dias\": {} }]")]
        [InlineData("[{ \"id\": 1, \"inicio\": \"06:00\", \"fim\": \"07:15\", \"dias\": {} }, { \"id\": 1, \"inicio\": \"08:00\", \"fim\": \"09:00\", \"dias\": {} }]")]
        [InlineData("[{ \"id\": 1, \"inicio\": \"6h\", \"fim\": \"07:15\", \"dias\": {} }]")]
        [InlineData("[{ \"id\": 1, \"inicio\": \"06:00\", \"fim\": \"07:15\", \"dias\": { \"feriado\": {} } }]")]
        [InlineData("[{ \"id\": 1, \"inicio\": \"06:00\", \"fim\": \"07:15\", \"dias\": { \"9\": {} } }]")]
        [InlineData("[{ \"id\": 1, \"inicio\": \"06:00\", \"fim\": \"07:15\", \"dias\": { \"segunda\": {}, \"segunda\": {} } }]")]
        [InlineData("[{ \"id\": 1, \"inicio\": \"06:00\", \"fim\": \"07:15\", \"dias\": { \"segunda\": { \"finalLigado\": false, \"expiraEm\": \"amanha\" } } }]")]
        [InlineData("[{ \"id\": 1, \"inicio\": \"06:00\", \"fim\": \"07:15\" }]")]
        [InlineData("[null]")]
        public void EdicaoManualInvalidaViraBakEComecaLimpo(string horarios)
        {
            VerificarPreservado(CriarJson(horarios));
        }

        [Fact]
        public void SecaoComNomeErradoNaoViraGradeVazia()
        {
            VerificarPreservado(CriarJson(DoisHorarios).Replace("\"horarios\"", "\"horario\""));
        }

        [Fact]
        public void ConteudoSobrandoNoFimEInvalido()
        {
            VerificarPreservado(CriarJson(DoisHorarios) + "}");
        }

        [Fact]
        public void EdicaoManualValidaEAceita()
        {
            File.WriteAllText(
                _pasta.Config,
                CriarJson("[{ \"id\": 1, \"inicio\": \"6:00\", \"fim\": \"07:15\", \"dias\": { \"Segunda\": null } }] // manha"));

            ConfiguracaoDoApp configuracao = CriarRepository().Carregar();

            Assert.Equal(TimeSpan.FromHours(6), configuracao.Grade.Horarios.Single().Inicio);
            Assert.NotNull(configuracao.Grade.ObterCelula(1, DiaDaSemana.Segunda));
            Assert.Empty(_registro.Falhas);
        }

        [Fact]
        public void SegundoArquivoCorrompidoNaoApagaOPrimeiroBak()
        {
            foreach (string conteudo in new[] { "primeiro", "segundo", "terceiro" })
            {
                File.WriteAllText(_pasta.Config, conteudo);
                CriarRepository().Carregar();
            }

            Assert.Equal("terceiro", File.ReadAllText(_pasta.Config + ".bak"));
            Assert.Equal("primeiro", File.ReadAllText(_pasta.Config + ".bak.1"));
            Assert.Equal("segundo", File.ReadAllText(_pasta.Config + ".bak.2"));
        }

        [Fact]
        public void GradePerdidaGeraAvisoQueSobreviveAReabrir()
        {
            File.WriteAllText(_pasta.Config, "{ \"versaoDoEsquema\": 3, \"horarios\": [");
            JsonConfiguracaoRepository repository = CriarRepository();
            repository.Carregar();
            Assert.Contains("config.json.bak", repository.AvisoDeLeitura);

            repository = CriarRepository();
            repository.Carregar();
            Assert.Contains("config.json.bak", repository.AvisoDeLeitura);

            File.WriteAllText(_pasta.Config, CriarJson(DoisHorarios));
            repository.Carregar();
            Assert.Null(repository.AvisoDeLeitura);
        }

        [Theory]
        [InlineData("config.json.bak")]
        [InlineData("config.v2.bak.json")]
        public void GradeVaziaComCopiaTambemVaziaNaoAvisa(string nome)
        {
            string copia = Path.Combine(_pasta.Caminho, nome);
            File.WriteAllText(copia, CriarJson("[]"));
            File.WriteAllText(_pasta.Config, CriarJson("[]"));
            JsonConfiguracaoRepository repository = CriarRepository();

            repository.Carregar();

            Assert.Null(repository.AvisoDeLeitura);
            Assert.Equal(CriarJson("[]"), File.ReadAllText(copia));
            Assert.Equal(2, Directory.GetFiles(_pasta.Caminho).Length);
            Assert.Empty(_registro.Falhas);
        }

        /// <summary>Uma copia vazia mais nova nao pode esconder a que ainda tem a grade.</summary>
        [Fact]
        public void GradeVaziaApontaACopiaQueTemHorarios()
        {
            string cheia = _pasta.Config + ".bak";
            File.WriteAllText(cheia, CriarJson(DoisHorarios));
            File.SetLastWriteTimeUtc(cheia, DateTime.UtcNow.AddDays(-1));
            File.WriteAllText(Path.Combine(_pasta.Caminho, "config.v2.bak.json"), CriarJson("[]"));
            File.WriteAllText(_pasta.Config, CriarJson("[]"));
            JsonConfiguracaoRepository repository = CriarRepository();

            repository.Carregar();

            Assert.Contains(cheia, repository.AvisoDeLeitura);
        }

        [Fact]
        public void GradeVaziaComCopiaQueNaoAbreAvisa()
        {
            string copia = _pasta.Config + ".bak";
            File.WriteAllText(copia, CriarJson(DoisHorarios));
            File.WriteAllText(_pasta.Config, CriarJson("[]"));
            JsonConfiguracaoRepository repository = CriarRepository();

            using (File.Open(copia, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                repository.Carregar();
            }

            Assert.Contains(copia, repository.AvisoDeLeitura);
        }

        [Fact]
        public void ArquivoBloqueadoNaoESobrescrito()
        {
            string conteudo = CriarJson(DoisHorarios);
            File.WriteAllText(_pasta.Config, conteudo);
            JsonConfiguracaoRepository repository = CriarRepository();

            using (File.Open(_pasta.Config, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                ConfiguracaoDoApp ilegivel = repository.Carregar();
                Assert.Empty(ilegivel.Grade.Horarios);
                Assert.False(ilegivel.Audio.VolumeConhecido);
                Assert.Single(_registro.Falhas);
                Assert.NotNull(repository.AvisoDeLeitura);
                Assert.Throws<IOException>(() => repository.Salvar(new ConfiguracaoDoApp()));
            }

            Assert.Equal(conteudo, File.ReadAllText(_pasta.Config));
            Assert.Equal(2, CriarRepository().Carregar().Grade.Horarios.Count);

            repository.Salvar(new ConfiguracaoDoApp());
            Assert.Equal(conteudo, File.ReadAllText(_pasta.Config + ".bak"));
        }

        [Fact]
        public void FalhaAoGravarLancaEMantemOArquivoAnterior()
        {
            JsonConfiguracaoRepository repository = CriarRepository();
            repository.Carregar();
            byte[] anterior = File.ReadAllBytes(_pasta.Config);

            using (File.Open(_pasta.Config, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                Assert.ThrowsAny<Exception>(() => repository.Salvar(CriarComVolume(10)));
            }

            Assert.Equal(anterior, File.ReadAllBytes(_pasta.Config));
        }

        [Fact]
        public void TemporarioDeQuedaDeEnergiaNaoAtrapalha()
        {
            CriarRepository().Salvar(CriarComVolume(20));
            File.WriteAllText(_pasta.Config + ".tmp", "{ \"versao\": 1, \"pad");

            Assert.Equal(20, CriarRepository().Carregar().Audio.VolumeMusica);
            CriarRepository().Salvar(CriarComVolume(30));

            Assert.Equal(30, CriarRepository().Carregar().Audio.VolumeMusica);
            Assert.Equal(new[] { _pasta.Config }, Directory.GetFiles(_pasta.Caminho));
        }

        [Fact]
        public void CadaAlteracaoDoServiceVaiParaODisco()
        {
            ConfiguracaoService service = new ConfiguracaoService(CriarRepository());

            service.Alterar(configuracao => configuracao.ComAudio(new ConfiguracaoDeAudio(42)));
            Assert.Equal(42, CriarRepository().Carregar().Audio.VolumeMusica);

            service.Alterar(configuracao => configuracao.ComAudio(new ConfiguracaoDeAudio(43)));
            Assert.Equal(43, CriarRepository().Carregar().Audio.VolumeMusica);
        }

        [Fact]
        public void VersaoAntigaPassaPorTodosOsPassosEFicaGravada()
        {
            string antigo = CriarJson(DoisHorarios)
                .Replace("\"versaoDoEsquema\": 3", "\"versao\": 1")
                .Replace("\"volumeMusica\"", "\"volume\"");
            File.WriteAllText(_pasta.Config, antigo);
            MigradorDeConfiguracao migrador = new MigradorDeConfiguracao(
                3,
                new MigracaoFalsa(2, json =>
                {
                    new Migracao2Para3().Aplicar(json);
                    json["audio"]["volumeMusica"] = json["audio"]["volumeIntermediario"];
                }),
                new MigracaoFalsa(1, json =>
                {
                    json["audio"]["volumeIntermediario"] = json["audio"]["volume"];
                }));

            ConfiguracaoDoApp configuracao =
                new JsonConfiguracaoRepository(_pasta.Caminhos, _registro, migrador).Carregar();

            Assert.Equal(80, configuracao.Audio.VolumeMusica);
            Assert.Equal(2, configuracao.Grade.Horarios.Count);
            Assert.Equal(3, JObject.Parse(File.ReadAllText(_pasta.Config)).Value<int>("versaoDoEsquema"));
            Assert.Equal(antigo, File.ReadAllText(_pasta.Caminhos.ObterBackupDaVersao(1)));
            Assert.Equal(80, CriarRepository().Carregar().Audio.VolumeMusica);
            Assert.Empty(_registro.Falhas);
        }

        [Theory]
        [InlineData("\"versaoDoEsquema\": \"um\"")]
        [InlineData("\"versao\": null")]
        [InlineData("\"versaoDoEsquma\": 3")]
        public void SemVersaoLegivelViraBak(string versao)
        {
            VerificarPreservado(CriarJson(DoisHorarios).Replace("\"versaoDoEsquema\": 3", versao));
        }

        [Fact]
        public void CampoOpcionalAusenteFicaComOPadraoECampoDesconhecidoEIgnorado()
        {
            const string Desconhecido = "\"campoQueNaoExiste\": { \"a\": [1] }, ";
            string horarios = "[{ " + Desconhecido + "\"id\": 1, \"inicio\": \"06:00\", \"fim\": \"07:15\", \"dias\": { "
                + "\"segunda\": { " + Desconhecido + "\"horarioProprio\": { " + Desconhecido
                + "\"minutosPreFinal\": 5 } } } }]";
            File.WriteAllText(
                _pasta.Config,
                CriarJson(horarios)
                    .Replace("\"versaoDoEsquema\"", Desconhecido + "\"versaoDoEsquema\"")
                    .Replace("\"volumeMusica\"", Desconhecido + "\"volumeMusica\"")
                    .Replace("\"somFinal\"", Desconhecido + "\"somFinal\""));

            ConfiguracaoDoApp configuracao = CriarRepository().Carregar();

            Horario horario = configuracao.Grade.ObterHorario(1);
            Assert.Null(horario.PreFinalLigado);
            Assert.Null(horario.FinalLigado);
            Assert.Null(horario.MinutosPreFinal);
            Assert.False(configuracao.Grade.ObterCelula(1, DiaDaSemana.Segunda).CadeadoFechado);
            Assert.Equal(5, configuracao.Grade.ObterHorarioDoDia(1, DiaDaSemana.Segunda).MinutosPreFinal);
            Assert.Null(configuracao.Audio.DispositivoBipId);
            Assert.Empty(_registro.Falhas);
            Assert.Empty(_registro.Avisos);
        }

        [Fact]
        public void InjecaoDeDependenciaUsaOArquivoDaPastaBase()
        {
            ServiceCollection services = new ServiceCollection();
            ConfiguradorDeServicos.Registrar(services, _pasta.Caminhos);
            services.AddSingleton<IRegistroDeBips>(_registro);

            using (ServiceProvider provider = services.BuildServiceProvider())
            {
                Assert.IsType<JsonConfiguracaoRepository>(provider.GetRequiredService<IConfiguracaoRepository>());
                Assert.NotNull(provider.GetRequiredService<IConfiguracaoService>().Atual);
            }

            Assert.True(File.Exists(_pasta.Config));
        }

        private static ConfiguracaoDoApp CriarComVolume(int volume)
        {
            return new ConfiguracaoDoApp().ComAudio(new ConfiguracaoDeAudio(volume));
        }

        private static string CriarJson(string horarios)
        {
            return @"{
                ""versaoDoEsquema"": 3,
                ""padraoGlobal"": {
                    ""preFinalLigado"": true, ""finalLigado"": true, ""minutosPreFinal"": 10,
                    ""somPreFinal"": ""a.wav"", ""somFinal"": ""b.wav"" },
                ""audio"": { ""volumeMusica"": 80 },
                ""horarios"": " + horarios + @"
            }";
        }

        private static string Descrever(Horario horario)
        {
            return string.Join("|", horario.Id, horario, horario.PreFinalLigado, horario.MinutosPreFinal);
        }

        private static string Descrever(CelulaGrade celula)
        {
            return string.Join(
                "|",
                celula.HorarioId,
                celula.Dia,
                celula.PreFinalLigado,
                celula.FinalLigado,
                celula.CadeadoFechado,
                celula.Guardado?.Inicio,
                celula.Guardado?.Fim,
                celula.Guardado?.MinutosPreFinal,
                celula.ExpiraEm);
        }

        private JsonConfiguracaoRepository CriarRepository()
        {
            return new JsonConfiguracaoRepository(_pasta.Caminhos, _registro);
        }

        private void VerificarPreservado(string conteudo)
        {
            File.WriteAllText(_pasta.Config, conteudo, new UTF8Encoding(false));

            ConfiguracaoDoApp configuracao = CriarRepository().Carregar();

            Assert.Empty(configuracao.Grade.Horarios);
            Assert.Equal(conteudo, File.ReadAllText(_pasta.Config + ".bak"));
            Assert.NotEmpty(_registro.Falhas);
            Assert.False(configuracao.Audio.VolumeConhecido);
            Assert.DoesNotContain("volumeMusica", File.ReadAllText(_pasta.Config));

            // Reaberto sem ninguem mexer na barrinha, o volume continua desconhecido; escolhido, e gravado.
            _registro.Falhas.Clear();
            JsonConfiguracaoRepository repository = CriarRepository();
            Assert.False(repository.Carregar().Audio.VolumeConhecido);
            repository.Salvar(CriarComVolume(ConfiguracaoDeAudio.VolumeMaximo));
            Assert.True(CriarRepository().Carregar().Audio.VolumeConhecido);
            Assert.Empty(_registro.Falhas);
        }
    }
}
