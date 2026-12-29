using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using PadelAlarm.Core.Domain;
using PadelAlarm.Infrastructure.Storage;
using PadelAlarm.Infrastructure.Storage.Documentos;
using Xunit;

namespace PadelAlarm.Tests.Persistencia
{
    /// <summary>
    /// configs/ tem um config.json gravado pelo proprio app em cada versao do formato ja liberada. O que foi liberado nao
    /// se corrige: um exemplo so pode ser criado, nunca alterado. O da versao 1 e conferido em Migracao1Para2Tests.
    /// </summary>
    public sealed class ExemplosDeCadaVersaoTests : IDisposable
    {
        private readonly PastaTemporaria _pasta = new PastaTemporaria();
        private readonly RegistroDeBipsFalso _registro = new RegistroDeBipsFalso();

        public void Dispose()
        {
            _pasta.Dispose();
        }

        [Theory]
        [InlineData(2)]
        [InlineData(3)]
        public void NadaSePerde(int versao)
        {
            File.Copy(ObterExemplo(versao), _pasta.Config);

            Conferir(CriarRepository().Carregar());
            Conferir(CriarRepository().Carregar());

            Assert.Empty(_registro.Falhas);
            Assert.Equal(ConfiguracaoDocumento.VersaoAtual - versao, _registro.Avisos.Count);
        }

        /// <summary>
        /// Falha quando VersaoAtual sobe sozinha. Faltam entao a migracao, registrada em
        /// MigradorDeConfiguracao.CriarPadrao, e o exemplo em configs, incluido tambem em NadaSePerde.
        /// </summary>
        [Fact]
        public void TodaVersaoTemExemploEMigracaoParaASeguinte()
        {
            int[] versoes = Enumerable.Range(1, ConfiguracaoDocumento.VersaoAtual).ToArray();

            Assert.All(versoes, versao => Assert.True(File.Exists(ObterExemplo(versao)), "Falta " + ObterExemplo(versao)));
            Assert.Equal(versoes, versoes.Select(LerVersaoDoExemplo));
            Assert.Equal(
                versoes.Skip(1).Select(versao => (versao - 1) + " para " + versao),
                MigradorDeConfiguracao.CriarPadrao().Migracoes.Select(migracao => migracao.De + " para " + migracao.Para));
        }

        /// <summary>
        /// Falha quando um campo muda de nome, de lugar ou de sentido sem a versao subir. Campo novo pode aparecer.
        /// </summary>
        [Fact]
        public void OFormatoGravadoHojeAindaEODaVersaoAtual()
        {
            string exemplo = ObterExemplo(ConfiguracaoDocumento.VersaoAtual);
            File.Copy(exemplo, _pasta.Config);
            CriarRepository().Salvar(CriarRepository().Carregar());

            JObject gravado = JObject.Parse(File.ReadAllText(_pasta.Config));

            Assert.All(
                JObject.Parse(File.ReadAllText(exemplo)).Descendants().OfType<JValue>(),
                valor => Assert.Equal(valor, gravado.SelectToken(valor.Path)));
        }

        private static string ObterExemplo(int versao)
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "configs", "config-v" + versao + ".json");
        }

        private static int LerVersaoDoExemplo(int versao)
        {
            JObject exemplo = JObject.Parse(File.ReadAllText(ObterExemplo(versao)));
            return (int)(exemplo[MigradorDeConfiguracao.CampoDaVersao]
                ?? exemplo[MigradorDeConfiguracao.CampoAntigoDaVersao]);
        }

        private static void Conferir(ConfiguracaoDoApp lida)
        {
            Assert.True(lida.PadraoGlobal.PreFinalLigado);
            Assert.True(lida.PadraoGlobal.FinalLigado);
            Assert.Equal(12, lida.PadraoGlobal.MinutosPreFinal);
            Assert.Equal("apito-início.mp3", lida.PadraoGlobal.SomPreFinal);
            Assert.Equal("gongo.wav", lida.PadraoGlobal.SomFinal);
            Assert.Equal(65, lida.Audio.VolumeMusica);
            Assert.Equal("{0.0.0.00000000}.{musica}", lida.Audio.DispositivoMusicaId);
            Assert.Equal("{0.0.0.00000000}.{bip}", lida.Audio.DispositivoBipId);

            GradeSemanal grade = lida.Grade;
            Assert.Equal(
                new[]
                {
                    "1|06:00-07:15|||", "2|07:15-08:30|True|False|5", "3|14:00-15:15|||", "5|20:00-21:15|||",
                    "4|23:30-00:45|||"
                },
                grade.Horarios.Select(horario => string.Join(
                    "|", horario.Id, horario, horario.PreFinalLigado, horario.FinalLigado, horario.MinutosPreFinal)));

            // O horario 5 nunca foi replicado para a semana.
            Assert.Equal(4 * 7, grade.Celulas.Count);
            Assert.DoesNotContain(grade.Celulas, celula => celula.HorarioId == 5);
            Assert.Equal(
                new[] { "1|Terca|False|True|cadeado", "3|Sexta|True|True|cadeado", "4|Quarta||False|2027-01-07T00:50:00" },
                grade.Celulas.Where(celula => celula.CadeadoFechado || celula.PossuiAlteracao).Select(Descrever));
            Assert.Equal(
                new[] { "1|Terca|05:30:00|06:45:00|", "2|Quinta|||8", "3|Sabado|14:30:00|15:30:00|" },
                grade.Excecoes
                    .OrderBy(excecao => excecao.HorarioId)
                    .Select(excecao => string.Join(
                        "|", excecao.HorarioId, excecao.Dia, excecao.Inicio, excecao.Fim, excecao.MinutosPreFinal)));
        }

        private static string Descrever(CelulaGrade celula)
        {
            return string.Join(
                "|",
                celula.HorarioId,
                celula.Dia,
                celula.PreFinalLigado,
                celula.FinalLigado,
                celula.CadeadoFechado ? "cadeado" : celula.ExpiraEm?.ToString("s"));
        }

        private JsonConfiguracaoRepository CriarRepository()
        {
            return new JsonConfiguracaoRepository(_pasta.Caminhos, _registro);
        }
    }
}
