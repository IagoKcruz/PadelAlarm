using System;
using System.IO;
using System.Threading.Tasks;
using PadelAlarm.Core.Application;
using PadelAlarm.Infrastructure.Registro;
using PadelAlarm.Tests.Apoio;
using PadelAlarm.Tests.Persistencia;
using Xunit;

namespace PadelAlarm.Tests.Integracao
{
    public class MarcadorDeVerificacaoTests
    {
        private static readonly DateTime Momento = CenarioDeGrade.Segunda.AddHours(7).AddTicks(1);

        [Fact]
        public void GuardaOInstanteExatoEUltimoValeEArquivoEstragadoViraNull()
        {
            using (PastaTemporaria pasta = new PastaTemporaria())
            {
                CaminhosDoApp caminhos = new CaminhosDoApp(pasta.Caminho);
                MarcadorDeVerificacaoEmArquivo marcador = new MarcadorDeVerificacaoEmArquivo(caminhos);
                Assert.Null(marcador.Ler());

                marcador.Gravar(Momento.AddDays(-1));
                marcador.Gravar(Momento);
                Assert.Equal(Momento, new MarcadorDeVerificacaoEmArquivo(caminhos).Ler());

                string arquivo = Assert.Single(Directory.GetFiles(caminhos.PastaLogs));
                File.WriteAllText(arquivo, "2027-01-");
                Assert.Null(marcador.Ler());
            }
        }

        [Fact]
        public void PastaImpossivelDeCriarNaoLancaExcecao()
        {
            using (PastaTemporaria pasta = new PastaTemporaria())
            {
                Directory.CreateDirectory(pasta.Caminho);
                string ocupado = Path.Combine(pasta.Caminho, "arquivo");
                File.WriteAllText(ocupado, string.Empty);
                MarcadorDeVerificacaoEmArquivo marcador =
                    new MarcadorDeVerificacaoEmArquivo(new CaminhosDoApp(ocupado));

                marcador.Gravar(Momento);

                Assert.Null(marcador.Ler());
            }
        }

        [Fact]
        public async Task ReabrirOAppDeVerdadeTocaOBipRecenteUmaVezSo()
        {
            using (AppIntegrado app = new AppIntegrado())
            {
                app.CadastrarHorario("06:00", "07:15");
                app.Configuracao.Alterar(configuracao => configuracao.ComPadraoGlobal(
                    new PadelAlarm.Core.Domain.ConfiguracaoBip(false, true, 10, "a.wav", "b.wav")));
                app.Agendador.Iniciar();
                await app.TickEm(CenarioDeGrade.Segunda.Add(CenarioDeGrade.Hora("07:14:50")));

                app.Reabrir(CenarioDeGrade.Segunda.Add(CenarioDeGrade.Hora("07:15:20")));
                app.Agendador.Iniciar();
                await app.Agendador.Verificar();
                Assert.Single(app.Audio.Tocados);

                app.Reabrir(CenarioDeGrade.Segunda.Add(CenarioDeGrade.Hora("07:15:40")));
                app.Agendador.Iniciar();
                await app.Agendador.Verificar();
                Assert.Single(app.Audio.Tocados);
            }
        }
    }
}
