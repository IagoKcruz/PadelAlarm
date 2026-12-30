using System;
using System.IO;
using Newtonsoft.Json.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Infrastructure.Storage;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests.Persistencia
{
    /// <summary>O campo guardadoPeloCadeado e opcional: entrou no formato 3 sem migracao.</summary>
    public sealed class CelulaTravadaNoArquivoTests : IDisposable
    {
        private readonly PastaTemporaria _pasta = new PastaTemporaria();
        private readonly RegistroDeBipsFalso _registro = new RegistroDeBipsFalso();

        public void Dispose()
        {
            _pasta.Dispose();
        }

        [Fact]
        public void ArquivoSemOCampoCongelaOQueATravadaMostraSemSerRegravado()
        {
            CopiarExemplo("config-v3.json");
            byte[] original = File.ReadAllBytes(_pasta.Config);

            GradeSemanal grade = CriarRepository().Carregar().Grade;

            Assert.Equal("05:30-06:45|12", Descrever(grade, 1, DiaDaSemana.Terca));
            Assert.Equal("14:00-15:15|12", Descrever(grade, 3, DiaDaSemana.Sexta));
            Assert.Equal(original, File.ReadAllBytes(_pasta.Config));
        }

        [Fact]
        public void OQueFoiCongeladoVaiParaOArquivoNaProximaGravacao()
        {
            CopiarExemplo("config-v3.json");
            ConfiguracaoService service = new ConfiguracaoService(CriarRepository());
            GradeService grade = new GradeService(service, new RelogioFalso(new DateTime(2027, 1, 4, 8, 0, 0)));

            service.Alterar(atual => atual.ComPadraoGlobal(new ConfiguracaoBip(minutosPreFinal: 3)));
            grade.AtualizarHorario(3, new TimeSpan(13, 0, 0), new TimeSpan(14, 0, 0));

            GradeSemanal lida = CriarRepository().Carregar().Grade;
            Assert.Equal("14:00-15:15|12", Descrever(lida, 3, DiaDaSemana.Sexta));
            Assert.Null(lida.ObterCelula(3, DiaDaSemana.Quinta).Guardado);
            JToken dias = JObject.Parse(File.ReadAllText(_pasta.Config))["horarios"][2]["dias"];
            Assert.Equal(
                "{\"inicio\":\"14:00\",\"fim\":\"15:15\",\"minutosPreFinal\":12}",
                dias["sexta"]["guardadoPeloCadeado"].ToString(Newtonsoft.Json.Formatting.None));
            Assert.Null(dias["quinta"]["guardadoPeloCadeado"]);
        }

        [Fact]
        public void ExemploComOCampoChegaInteiro()
        {
            CopiarExemplo("config-v3-cadeado.json");

            GradeSemanal grade = CriarRepository().Carregar().Grade;

            Assert.Equal("05:30-06:45|20", Descrever(grade, 1, DiaDaSemana.Terca));
            Assert.Equal("06:00-07:15", grade.ObterHorario(1).ToString());
            Assert.Equal(8, grade.ObterExcecao(1, DiaDaSemana.Terca).MinutosPreFinal);
            Assert.False(grade.ObterCelula(1, DiaDaSemana.Terca).PreFinalLigado);
            Assert.Empty(_registro.Falhas);

            string gravado = File.ReadAllText(_pasta.Config);
            CriarRepository().Salvar(CriarRepository().Carregar());
            Assert.True(JToken.DeepEquals(JObject.Parse(gravado), JObject.Parse(File.ReadAllText(_pasta.Config))));
        }

        private static string Descrever(GradeSemanal grade, int horarioId, DiaDaSemana dia)
        {
            return grade.ObterHorarioDoDia(horarioId, dia)
                + "|" + grade.ObterCelula(horarioId, dia).Guardado.MinutosPreFinal;
        }

        private void CopiarExemplo(string nome)
        {
            File.Copy(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "configs", nome), _pasta.Config);
        }

        private JsonConfiguracaoRepository CriarRepository()
        {
            return new JsonConfiguracaoRepository(_pasta.Caminhos, _registro);
        }
    }
}
