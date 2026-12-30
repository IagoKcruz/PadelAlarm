using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using PadelAlarm.Core.Domain;
using PadelAlarm.Infrastructure.Storage;
using Xunit;

namespace PadelAlarm.Tests.Persistencia
{
    /// <summary>
    /// configs/config-v1.json e um recorte do arquivo gravado pelo app da versao 1, com toggles, cadeados, expiraEm e
    /// dispositivos preenchidos.
    /// </summary>
    public sealed class Migracao1Para2Tests : IDisposable
    {
        private static readonly byte[] Original = File.ReadAllBytes(
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "configs", "config-v1.json"));

        private readonly PastaTemporaria _pasta = new PastaTemporaria();
        private readonly RegistroDeBipsFalso _registro = new RegistroDeBipsFalso();

        public Migracao1Para2Tests()
        {
            File.WriteAllBytes(_pasta.Config, Original);
        }

        private string CopiaDaVersao1
        {
            get { return _pasta.Caminhos.ObterBackupDaVersao(1); }
        }

        public void Dispose()
        {
            _pasta.Dispose();
        }

        [Fact]
        public void NadaSePerde()
        {
            CriarRepository().Carregar();
            ConfiguracaoDoApp lida = CriarRepository().Carregar();

            Assert.Equal(12, lida.PadraoGlobal.MinutosPreFinal);
            Assert.Equal("bip-simples.wav", lida.PadraoGlobal.SomPreFinal);
            Assert.Equal("gongo.wav", lida.PadraoGlobal.SomFinal);
            Assert.Equal(65, lida.Audio.VolumeMusica);
            Assert.Equal("{0.0.0.00000000}.{musica}", lida.Audio.DispositivoMusicaId);
            Assert.Equal("{0.0.0.00000000}.{bip}", lida.Audio.DispositivoBipId);

            GradeSemanal grade = lida.Grade;
            Assert.Equal(
                new[] { "06:00-07:15", "07:15-08:30", "23:30-00:45" },
                grade.Horarios.Select(horario => horario.ToString()));
            Assert.Equal(new[] { 1, 2, 15 }, grade.Horarios.Select(horario => horario.Id));
            Assert.All(grade.Horarios, horario => Assert.Null(horario.FinalLigado));
            Assert.False(grade.ObterHorario(2).PreFinalLigado);
            Assert.Equal(5, grade.ObterHorario(2).MinutosPreFinal);
            Assert.Equal(21, grade.Celulas.Count);
            Assert.Empty(grade.Excecoes);

            CelulaGrade travada = grade.ObterCelula(1, DiaDaSemana.Terca);
            Assert.True(travada.CadeadoFechado);
            Assert.False(travada.PreFinalLigado);

            // A versao 1 guardava so o que foi mudado; a travada fica com tudo o que mostrava.
            Assert.True(travada.FinalLigado);
            Assert.Equal("06:00-07:15", grade.ObterHorarioDoDia(1, DiaDaSemana.Terca).ToString());
            Assert.Equal(10, travada.Guardado.MinutosPreFinal);

            CelulaGrade temporaria = grade.ObterCelula(15, DiaDaSemana.Domingo);
            Assert.False(temporaria.CadeadoFechado);
            Assert.Null(temporaria.PreFinalLigado);
            Assert.False(temporaria.FinalLigado);
            Assert.Equal(new DateTime(2027, 1, 4, 0, 45, 0), temporaria.ExpiraEm);
            Assert.Empty(_registro.Falhas);
            Assert.Equal(2, _registro.Avisos.Count);
        }

        [Fact]
        public void ArquivoFicaNaVersaoAtualComOOriginalGuardado()
        {
            CriarRepository().Carregar();

            JObject gravado = JObject.Parse(File.ReadAllText(_pasta.Config));
            Assert.Equal(3, gravado.Value<int>("versaoDoEsquema"));
            Assert.Null(gravado["versao"]);
            Assert.Equal(JTokenType.Null, gravado["horarios"][0]["finalLigado"].Type);
            Assert.Equal(Original, File.ReadAllBytes(CopiaDaVersao1));

            byte[] migrado = File.ReadAllBytes(_pasta.Config);
            CriarRepository().Carregar();
            Assert.Equal(migrado, File.ReadAllBytes(_pasta.Config));
            Assert.Equal(2, Directory.GetFiles(_pasta.Caminho).Length);
        }

        [Fact]
        public void CopiaAnteriorDiferenteNaoEApagada()
        {
            File.WriteAllText(CopiaDaVersao1, "outra");

            CriarRepository().Carregar();

            Assert.Equal(Original, File.ReadAllBytes(CopiaDaVersao1));
            Assert.Equal("outra", File.ReadAllText(CopiaDaVersao1 + ".1"));
        }

        [Fact]
        public void SemConseguirCopiarOOriginalEleViraBakNaProximaGravacao()
        {
            // Uma pasta com o nome da copia faz a gravacao dela falhar.
            Directory.CreateDirectory(CopiaDaVersao1);
            JsonConfiguracaoRepository repository = CriarRepository();

            ConfiguracaoDoApp configuracao = repository.Carregar();
            Assert.Equal(3, configuracao.Grade.Horarios.Count);
            Assert.Equal(Original, File.ReadAllBytes(_pasta.Config));
            Assert.Single(_registro.Falhas);

            repository.Salvar(configuracao);
            Assert.Equal(Original, File.ReadAllBytes(_pasta.Config + ".bak"));
            Assert.Equal(3, CriarRepository().Carregar().Grade.Horarios.Count);
        }

        [Fact]
        public void HorarioProprioCriadoDepoisDaMigracaoVaiEVoltaSemPerderOAntigo()
        {
            ConfiguracaoDoApp migrada = CriarRepository().Carregar();
            GradeSemanal grade = migrada.Grade;
            ExcecaoDeHorario naQuinta = new ExcecaoDeHorario(
                1, DiaDaSemana.Quinta, new TimeSpan(5, 30, 0), new TimeSpan(6, 45, 0), 7);
            CriarRepository().Salvar(migrada.ComGrade(
                new GradeSemanal(grade.Horarios, grade.Celulas, new[] { naQuinta })));

            GradeSemanal lida = CriarRepository().Carregar().Grade;

            Horario daQuinta = lida.ObterHorarioDoDia(1, DiaDaSemana.Quinta);
            Assert.Equal("05:30-06:45", daQuinta.ToString());
            Assert.Equal(7, daQuinta.MinutosPreFinal);
            Assert.Equal("06:00-07:15", lida.ObterHorarioDoDia(1, DiaDaSemana.Quarta).ToString());
            Assert.Single(lida.Excecoes);
            Assert.True(lida.ObterCelula(1, DiaDaSemana.Terca).CadeadoFechado);
            Assert.False(lida.ObterCelula(1, DiaDaSemana.Terca).PreFinalLigado);
            Assert.Equal(
                new DateTime(2027, 1, 4, 0, 45, 0), lida.ObterCelula(15, DiaDaSemana.Domingo).ExpiraEm);
            Assert.Equal(Original, File.ReadAllBytes(CopiaDaVersao1));
            Assert.Empty(_registro.Falhas);
        }

        private JsonConfiguracaoRepository CriarRepository()
        {
            return new JsonConfiguracaoRepository(_pasta.Caminhos, _registro);
        }
    }
}
