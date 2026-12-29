using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using PadelAlarm.Core.Domain;
using PadelAlarm.Infrastructure.Storage;
using Xunit;

namespace PadelAlarm.Tests.Persistencia
{
    /// <summary>O que a versao 2 do config.json acrescentou: horario proprio do dia e bip final por horario.</summary>
    public sealed class HorarioProprioNoArquivoTests : IDisposable
    {
        private readonly PastaTemporaria _pasta = new PastaTemporaria();
        private readonly RegistroDeBipsFalso _registro = new RegistroDeBipsFalso();

        public void Dispose()
        {
            _pasta.Dispose();
        }

        [Fact]
        public void ExcecoesVaoEVoltam()
        {
            ExcecaoDeHorario[] excecoes =
            {
                new ExcecaoDeHorario(1, DiaDaSemana.Terca, new TimeSpan(6, 10, 0), new TimeSpan(7, 0, 0), 5),
                new ExcecaoDeHorario(1, DiaDaSemana.Quinta, null, null, 3),
                new ExcecaoDeHorario(2, DiaDaSemana.Terca, new TimeSpan(23, 0, 30), new TimeSpan(0, 15, 0))
            };

            GradeSemanal lida = GravarELer(new GradeSemanal(
                new[] { CriarHorario(1, 6), CriarHorario(2, 8) },
                Calendario.DiasDaSemana.SelectMany(dia => new[] { new CelulaGrade(1, dia), new CelulaGrade(2, dia) }),
                excecoes));

            Assert.Equal(excecoes.Select(Descrever), lida.Excecoes.Select(Descrever));
            Assert.Equal("06:10-07:00", lida.ObterHorarioDoDia(1, DiaDaSemana.Terca).ToString());
            Assert.Equal("06:00-07:15", lida.ObterHorarioDoDia(1, DiaDaSemana.Quarta).ToString());
        }

        [Theory]
        [InlineData(null)]
        [InlineData(true)]
        [InlineData(false)]
        public void FinalLigadoDoHorarioVaiEVoltaSemMexerNoPreFinal(bool? finalLigado)
        {
            Horario lido = GravarELer(new GradeSemanal(
                new[] { new Horario(1, TimeSpan.FromHours(6), new TimeSpan(7, 15, 0), true, 5, finalLigado) },
                Array.Empty<CelulaGrade>())).ObterHorario(1);

            Assert.Equal(finalLigado, lido.FinalLigado);
            Assert.True(lido.PreFinalLigado);
            Assert.Equal(5, lido.MinutosPreFinal);
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData(null, false)]
        [InlineData(null, true)]
        [InlineData(false, null)]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, null)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public void TogglesDaCelulaVaoEVoltamSeparados(bool? preFinalLigado, bool? finalLigado)
        {
            CelulaGrade lida = GravarELer(new GradeSemanal(
                new[] { CriarHorario(1, 6) },
                new[] { new CelulaGrade(1, DiaDaSemana.Sexta, preFinalLigado, finalLigado, true) }))
                .ObterCelula(1, DiaDaSemana.Sexta);

            Assert.Equal(preFinalLigado, lida.PreFinalLigado);
            Assert.Equal(finalLigado, lida.FinalLigado);
            Assert.True(lida.CadeadoFechado);
        }

        [Fact]
        public void SoOsDiasDiferentesDoMoldeGanhamHorarioProprioNoArquivo()
        {
            GravarELer(new GradeSemanal(
                new[] { CriarHorario(1, 6) },
                new[] { new CelulaGrade(1, DiaDaSemana.Segunda), new CelulaGrade(1, DiaDaSemana.Terca) },
                new[] { new ExcecaoDeHorario(1, DiaDaSemana.Terca, null, null, 5) }));

            JToken dias = JObject.Parse(File.ReadAllText(_pasta.Config))["horarios"][0]["dias"];

            Assert.Null(dias["segunda"]["horarioProprio"]);
            Assert.Equal("{\"minutosPreFinal\":5}", dias["terca"]["horarioProprio"].ToString(Newtonsoft.Json.Formatting.None));
        }

        [Fact]
        public void HorarioProprioEscritoAMaoEAceito()
        {
            File.WriteAllText(_pasta.Config, CriarJson("\"horarioProprio\": { \"inicio\": \"6:30\", \"fim\": \"07:10\" }"));

            GradeSemanal grade = CriarRepository().Carregar().Grade;

            Assert.Equal("06:30-07:10", grade.ObterHorarioDoDia(1, DiaDaSemana.Terca).ToString());
            Assert.Empty(_registro.Falhas);
        }

        [Theory]
        [InlineData("\"horarioProprio\": { \"inicio\": \"06:30\" }")]
        [InlineData("\"horarioProprio\": { \"fim\": \"07:00\" }")]
        [InlineData("\"horarioProprio\": { \"inicio\": \"6h30\", \"fim\": \"07:00\" }")]
        [InlineData("\"horarioProprio\": { \"inicio\": \"06:30\", \"fim\": \"25:00\" }")]
        [InlineData("\"horarioProprio\": { \"inicio\": \"06:30\", \"fim\": \"06:30\" }")]
        [InlineData("\"horarioProprio\": { \"inicio\": \"06:30\", \"fim\": \"07:30\" }")]
        [InlineData("\"horarioProprio\": { \"minutosPreFinal\": 0 }")]
        [InlineData("\"horarioProprio\": { \"minutos\": 5 }")]
        [InlineData("\"horarioProprio\": {}")]
        [InlineData("\"horarioPropio\": { \"minutosPreFinal\": 5 }")]
        public void HorarioProprioInvalidoViraBakEComecaLimpo(string campoDoDia)
        {
            string conteudo = CriarJson(campoDoDia);
            File.WriteAllText(_pasta.Config, conteudo);

            Assert.Empty(CriarRepository().Carregar().Grade.Horarios);

            Assert.Equal(conteudo, File.ReadAllText(_pasta.Config + ".bak"));
            Assert.NotEmpty(_registro.Falhas);
        }

        private static string CriarJson(string campoDaTerca)
        {
            return @"{
                ""versao"": 2,
                ""padraoGlobal"": {
                    ""preFinalLigado"": true, ""finalLigado"": true, ""minutosPreFinal"": 10,
                    ""somPreFinal"": ""a.wav"", ""somFinal"": ""b.wav"" },
                ""audio"": { ""volumeMusica"": 80 },
                ""horarios"": [
                    { ""id"": 1, ""inicio"": ""06:00"", ""fim"": ""07:15"", ""dias"": { ""terca"": { " + campoDaTerca + @" } } },
                    { ""id"": 2, ""inicio"": ""07:15"", ""fim"": ""08:30"", ""dias"": { ""terca"": {} } } ]
            }";
        }

        private static Horario CriarHorario(int id, int hora)
        {
            return new Horario(id, TimeSpan.FromHours(hora), new TimeSpan(hora + 1, 15, 0));
        }

        private static string Descrever(ExcecaoDeHorario excecao)
        {
            return string.Join(
                "|",
                excecao.HorarioId,
                excecao.Dia,
                excecao.Inicio,
                excecao.Fim,
                excecao.MinutosPreFinal);
        }

        private GradeSemanal GravarELer(GradeSemanal grade)
        {
            CriarRepository().Salvar(new ConfiguracaoDoApp().ComGrade(grade));
            GradeSemanal lida = CriarRepository().Carregar().Grade;
            Assert.Empty(_registro.Falhas);
            return lida;
        }

        private JsonConfiguracaoRepository CriarRepository()
        {
            return new JsonConfiguracaoRepository(_pasta.Caminhos, _registro);
        }
    }
}
