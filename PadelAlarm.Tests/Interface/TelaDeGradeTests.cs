using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Grade;
using PadelAlarm.Desktop.Telas;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class TelaDeGradeTests
    {
        private readonly CenarioDaInterface _cenario = new CenarioDaInterface();

        [Fact]
        public void CadaCheckBoxDesligaSoOQueDiz()
        {
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    Clicar(tela, ElementoDaMatriz.BipFinal, DiaDaSemana.Terca);
                    Clicar(tela, ElementoDaMatriz.BipPreFinal, DiaDaSemana.Quarta);
                    Clicar(tela, ElementoDaMatriz.TodosOsBips, DiaDaSemana.Quinta);
                }
            });

            Assert.Equal(CheckState.Indeterminate, Marcacao(ElementoDaMatriz.TodosOsBips, DiaDaSemana.Terca));
            Assert.Equal(CheckState.Unchecked, Marcacao(ElementoDaMatriz.BipFinal, DiaDaSemana.Terca));
            Assert.Equal(CheckState.Checked, Marcacao(ElementoDaMatriz.BipPreFinal, DiaDaSemana.Terca));
            Assert.Equal(CheckState.Unchecked, Marcacao(ElementoDaMatriz.BipPreFinal, DiaDaSemana.Quarta));
            Assert.Equal(CheckState.Unchecked, Marcacao(ElementoDaMatriz.TodosOsBips, DiaDaSemana.Quinta));
        }

        [Fact]
        public void TodosPelaMetadeLigaOsDois()
        {
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    Clicar(tela, ElementoDaMatriz.BipFinal, DiaDaSemana.Terca);
                    Clicar(tela, ElementoDaMatriz.TodosOsBips, DiaDaSemana.Terca);
                }
            });

            Assert.Equal(CheckState.Checked, Marcacao(ElementoDaMatriz.TodosOsBips, DiaDaSemana.Terca));
        }

        [Fact]
        public void CadeadoFechaEAbre()
        {
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    Clicar(tela, ElementoDaMatriz.TodosOsBips, DiaDaSemana.Terca);
                    Clicar(tela, ElementoDaMatriz.Cadeado, DiaDaSemana.Terca);
                    Assert.True(_cenario.Estado(DiaDaSemana.Terca).CadeadoFechado);

                    Clicar(tela, ElementoDaMatriz.Cadeado, DiaDaSemana.Terca);
                    Assert.Contains("voltou", tela.Resultado);
                }
            });

            Assert.False(_cenario.Estado(DiaDaSemana.Terca).CadeadoFechado);
            Assert.True(_cenario.Estado(DiaDaSemana.Terca).Configuracao.FinalLigado);
        }

        [Fact]
        public void ColunaDoDiaDesativaReativaEAvisaDosCadeados()
        {
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Primeiro, DiaDaSemana.Terca, true);
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    Clicar(tela, ElementoDaMatriz.CabecalhoDoDia, DiaDaSemana.Terca);
                    Assert.Contains("1 horário com cadeado", tela.Resultado);
                    Assert.False(_cenario.Base.Efetiva(_cenario.Base.Segundo, DiaDaSemana.Terca).FinalLigado);

                    Clicar(tela, ElementoDaMatriz.CabecalhoDoDia, DiaDaSemana.Terca);
                    Assert.True(_cenario.Base.Efetiva(_cenario.Base.Segundo, DiaDaSemana.Terca).FinalLigado);

                    Clicar(tela, ElementoDaMatriz.CabecalhoDoDia, DiaDaSemana.Quarta);
                    Assert.DoesNotContain("cadeado", tela.Resultado);
                }
            });
        }

        [Fact]
        public void FalhaAoGravarMostraMensagemEMantemOEstado()
        {
            _cenario.Base.Repository.FalhaAoSalvar = new IOException("em uso");
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    Clicar(tela, ElementoDaMatriz.TodosOsBips, DiaDaSemana.Terca);
                }
            });

            Assert.Contains("em uso", Assert.Single(_cenario.Mensageiro.Mensagens));
            Assert.True(_cenario.Estado(DiaDaSemana.Terca).Configuracao.FinalLigado);
        }

        [Theory]
        [InlineData(1366, 15)]
        [InlineData(1100, 15)]
        [InlineData(1366, 20)]
        public void CliqueNoCentroDeCadaAreaEncontraOAlvo(int largura, int alturaDaFonte)
        {
            GeometriaDaMatriz geometria = new GeometriaDaMatriz(alturaDaFonte, largura, 0);
            foreach (DiaDaSemana dia in Calendario.DiasDaSemana)
            {
                Rectangle celula = geometria.ObterCelula(1, dia);
                Rectangle cadeado = geometria.ObterCadeado(1, dia);
                Assert.True(celula.Contains(cadeado));
                Rectangle[] caixas = new[]
                    {
                        ElementoDaMatriz.TodosOsBips, ElementoDaMatriz.BipFinal, ElementoDaMatriz.BipPreFinal
                    }
                    .Select(elemento => geometria.ObterCheckBox(1, dia, elemento))
                    .ToArray();
                Assert.All(caixas, caixa => Assert.True(celula.Contains(caixa) && !caixa.IntersectsWith(cadeado)));
                Assert.False(caixas[0].IntersectsWith(caixas[1]) || caixas[1].IntersectsWith(caixas[2]));
            }
        }

        [Fact]
        public void MatrizLocalizaOAlvoPeloPonto()
        {
            ThreadDeTela.Executar(() =>
            {
                using (MatrizDaGrade matriz = new MatrizDaGrade())
                {
                    matriz.Size = new Size(1300, 600);
                    MontadorDaMatriz montador = new MontadorDaMatriz(
                        _cenario.Base.Configuracao, _cenario.Base.Grade, _cenario.Base.Relogio);
                    matriz.Mostrar(montador.Montar(), new System.Collections.Generic.HashSet<DiaDaSemana>(), DiaDaSemana.Segunda);
                    GeometriaDaMatriz geometria = new GeometriaDaMatriz(
                        matriz.Font.Height, 1300 - SystemInformation.VerticalScrollBarWidth, 0);

                    AlvoDaMatriz cadeado = matriz.LocalizarAlvo(Centro(geometria.ObterCadeado(1, DiaDaSemana.Domingo)));
                    AlvoDaMatriz dia = matriz.LocalizarAlvo(Centro(geometria.ObterCabecalho(DiaDaSemana.Sexta)));
                    AlvoDaMatriz menu = matriz.LocalizarAlvo(Centro(geometria.ObterMenu(0)));

                    Assert.True(cadeado.EhIgual(new AlvoDaMatriz(ElementoDaMatriz.Cadeado, 1, DiaDaSemana.Domingo)));
                    Assert.True(dia.EhIgual(new AlvoDaMatriz(ElementoDaMatriz.CabecalhoDoDia, -1, DiaDaSemana.Sexta)));
                    Assert.True(menu.EhIgual(new AlvoDaMatriz(ElementoDaMatriz.MenuDoHorario, 0, null)));
                }
            });
        }

        private static Point Centro(Rectangle area)
        {
            return new Point(area.X + (area.Width / 2), area.Y + (area.Height / 2));
        }

        private static void Clicar(TelaDeGrade tela, ElementoDaMatriz elemento, DiaDaSemana dia)
        {
            tela.Acionar(new AlvoDaMatriz(elemento, 0, dia), Point.Empty);
        }

        private CheckState Marcacao(ElementoDaMatriz elemento, DiaDaSemana dia)
        {
            return MarcacaoDaCelula.Obter(elemento, _cenario.Estado(dia).Configuracao);
        }
    }
}
