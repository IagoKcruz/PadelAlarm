using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Grade;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    /// <summary>
    /// O que cada mudanca manda pintar de novo. Que a parte pintada basta, quem confere pixel a pixel e o modo repintura do
    /// tools/PadelAlarm.Medidor.
    /// </summary>
    public class RepinturaDaMatrizTests
    {
        private readonly CenarioDaInterface _cenario = new CenarioDaInterface();

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void MouseSoRepintaOndeHaRealce(bool editavel)
        {
            Executar((matriz, areas) =>
            {
                matriz.Editavel = editavel;
                areas.Clear();
                Mover(matriz, ElementoDaMatriz.BipFinal, 0, DiaDaSemana.Terca);
                Mover(matriz, ElementoDaMatriz.Cadeado, 1, DiaDaSemana.Quarta);
                Assert.Empty(areas);

                Mover(matriz, ElementoDaMatriz.Menu, 1, DiaDaSemana.Quarta);
                Assert.Equal(editavel ? 1 : 0, areas.Count);
                Mover(matriz, ElementoDaMatriz.Tarde, -1, DiaDaSemana.Quinta);
                Assert.Equal(editavel ? 2 : 0, areas.Count);
                Chamar(matriz, "OnMouseLeave", EventArgs.Empty);
                Assert.Equal(editavel ? 3 : 0, areas.Count);
                Chamar(matriz, "OnMouseLeave", EventArgs.Empty);
                Assert.Equal(editavel ? 3 : 0, areas.Count);
            });
        }

        [Fact]
        public void PosicoesGuardadasAcompanhamOQueMuda()
        {
            for (int hora = 9; hora < 23; hora++)
            {
                _cenario.Base.Grade.AdicionarHorario(TimeSpan.FromHours(hora), TimeSpan.FromHours(hora + 1));
            }

            _cenario.Base.ReplicarFaltantes();
            Executar((matriz, areas) =>
            {
                ConferirPosicoes(matriz, false);
                Assert.Same(matriz.Geometria, matriz.Geometria);

                matriz.Rolar(-120);
                Assert.True(matriz.Geometria.ObterHorario(0).Y < matriz.Geometria.AlturaDoCabecalho);
                ConferirPosicoes(matriz, false);

                matriz.Size = new Size(1000, 500);
                ConferirPosicoes(matriz, false);

                using (Font maior = new Font(matriz.Font.FontFamily, matriz.Font.Size * 1.5F))
                {
                    int altura = matriz.Geometria.AlturaDaLinha;
                    matriz.Font = maior;
                    Assert.True(matriz.Geometria.AlturaDaLinha > altura);
                    ConferirPosicoes(matriz, false);

                    _cenario.Base.Grade.AplicarBip(
                        _cenario.Base.Primeiro, DiaDaSemana.Quarta, new AlteracaoDeBip(minutosPreFinal: 15));
                    _cenario.Base.Grade.DesativarDia(DiaDaSemana.Sexta);
                    Mostrar(matriz);
                    ConferirPosicoes(matriz, true);
                    Assert.Equal(CheckState.Checked, Marcacao(matriz, ElementoDaMatriz.Tarde, DiaDaSemana.Sexta));
                    Assert.Equal(CheckState.Unchecked, Marcacao(matriz, ElementoDaMatriz.Tarde, DiaDaSemana.Quinta));
                }
            });
        }

        [Fact]
        public void SemMudancaNaoRepintaNemTrocaOsAlvos()
        {
            Executar((matriz, areas) =>
            {
                IReadOnlyList<AlvoDaMatriz> alvos = matriz.Alvos;
                Mostrar(matriz);
                Assert.Empty(areas);
                Assert.Same(alvos, matriz.Alvos);

                // O realce some ao atualizar, ate o mouse andar de novo.
                matriz.Editavel = true;
                Mover(matriz, ElementoDaMatriz.Menu, 0, DiaDaSemana.Terca);
                areas.Clear();
                Mostrar(matriz);
                Rectangle menu = matriz.Geometria.ObterMenu(0, DiaDaSemana.Terca);
                Assert.Equal(Rectangle.Inflate(menu, 2, 2), Assert.Single(areas));
            });
        }

        [Fact]
        public void MudancaEmUmDiaRepintaSoAColunaDeleDeUmaVez()
        {
            Executar((matriz, areas) =>
            {
                _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Primeiro, DiaDaSemana.Terca, true);
                Mostrar(matriz);
                Rectangle celula = matriz.Geometria.ObterCelula(0, DiaDaSemana.Terca);
                Assert.Equal(Rectangle.Inflate(celula, 2, 2), Assert.Single(areas));

                areas.Clear();
                _cenario.Base.Grade.DesativarDia(DiaDaSemana.Quinta);
                Mostrar(matriz);
                Rectangle coluna = Rectangle.Union(
                    matriz.Geometria.ObterCabecalho(DiaDaSemana.Quinta), matriz.Geometria.ObterCelula(1, DiaDaSemana.Quinta));
                Rectangle pintada = Assert.Single(areas);
                Assert.Equal(coluna.X - 2, pintada.X);
                Assert.Equal(coluna.Right + 2, pintada.Right);
                Assert.True(pintada.Contains(coluna));
            });
        }

        [Fact]
        public void ViradaDeHorarioDeDiaEDeAlturaRepintamTudo()
        {
            Executar((matriz, areas) =>
            {
                HorarioNaData primeiro = Ocorrencia(DiaDaSemana.Segunda);
                ConferirTudo(matriz, areas, () => Mostrar(matriz, DiaDaSemana.Segunda, primeiro));
                Mostrar(matriz, DiaDaSemana.Segunda, Ocorrencia(DiaDaSemana.Segunda));
                Assert.Empty(areas);
                ConferirTudo(matriz, areas, () => Mostrar(matriz, DiaDaSemana.Terca, primeiro));
                ConferirTudo(matriz, areas, () => Mostrar(matriz, DiaDaSemana.Terca, Ocorrencia(DiaDaSemana.Terca)));
                ConferirTudo(matriz, areas, () => Mostrar(matriz, DiaDaSemana.Terca, null));

                _cenario.Base.Grade.AplicarBip(
                    _cenario.Base.Primeiro, DiaDaSemana.Quarta, new AlteracaoDeBip(minutosPreFinal: 15));
                ConferirTudo(matriz, areas, () => Mostrar(matriz, DiaDaSemana.Terca, null));
            });
        }

        private static void ConferirTudo(MatrizDaGrade matriz, List<Rectangle> areas, Action mudar)
        {
            areas.Clear();
            mudar();
            Assert.Contains(areas, area => area.Contains(matriz.ClientRectangle));
            areas.Clear();
        }

        private HorarioNaData Ocorrencia(DiaDaSemana dia)
        {
            return new HorarioNaData(
                _cenario.Base.Primeiro, dia, CenarioDeGrade.Segunda.AddHours(6), CenarioDeGrade.Segunda.AddHours(7.25));
        }

        private static CheckState Marcacao(MatrizDaGrade matriz, ElementoDaMatriz elemento, DiaDaSemana dia)
        {
            return matriz.ObterMarcacao(new AlvoDaMatriz(elemento, -1, dia));
        }

        /// <summary>Contra uma geometria calculada agora, com a rolagem que esta valendo.</summary>
        private static void ConferirPosicoes(MatrizDaGrade matriz, bool primeiraComFaixa)
        {
            GeometriaDaMatriz guardada = matriz.Geometria;
            int rolado = guardada.AlturaDoCabecalho - guardada.ObterHorario(0).Y;
            int rotulo = new[] { ElementoDaMatriz.TodosOsBips, ElementoDaMatriz.BipFinal, ElementoDaMatriz.BipPreFinal }
                .Max(elemento => TextRenderer.MeasureText(
                    MarcacaoDaCelula.ObterRotulo(elemento), matriz.Font, Size.Empty, TextFormatFlags.NoPadding).Width);
            GeometriaDaMatriz nova = new GeometriaDaMatriz(
                matriz.Font.Height,
                matriz.ClientSize.Width - SystemInformation.VerticalScrollBarWidth,
                rolado,
                new[] { primeiraComFaixa },
                rotulo);
            Assert.All(matriz.Alvos, alvo => Assert.Equal(nova.Obter(alvo), guardada.Obter(alvo)));
        }

        /// <param name="teste">Recebe a matriz com os 2 horarios do cenario e a lista das areas mandadas pintar.</param>
        private void Executar(Action<MatrizDaGrade, List<Rectangle>> teste)
        {
            ThreadDeTela.Executar(() =>
            {
                using (MatrizDaGrade matriz = new MatrizDaGrade())
                {
                    matriz.Size = new Size(1300, 600);
                    matriz.CreateControl();
                    Mostrar(matriz);
                    List<Rectangle> areas = new List<Rectangle>();
                    matriz.Invalidated += (remetente, argumentos) => areas.Add(argumentos.InvalidRect);
                    teste(matriz, areas);
                }
            });
        }

        private void Mostrar(MatrizDaGrade matriz, DiaDaSemana hoje = DiaDaSemana.Segunda, HorarioNaData atual = null)
        {
            matriz.Mostrar(
                new MontadorDaMatriz(_cenario.Base.Configuracao, _cenario.Base.Grade).Montar(), hoje, atual);
        }

        private static void Mover(MatrizDaGrade matriz, ElementoDaMatriz elemento, int linha, DiaDaSemana dia)
        {
            Rectangle area = matriz.Geometria.Obter(new AlvoDaMatriz(elemento, linha, dia));
            Chamar(
                matriz,
                "OnMouseMove",
                new MouseEventArgs(MouseButtons.None, 0, area.X + (area.Width / 2), area.Y + (area.Height / 2), 0));
        }

        private static void Chamar(MatrizDaGrade matriz, string metodo, EventArgs argumentos)
        {
            typeof(MatrizDaGrade)
                .GetMethod(metodo, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(matriz, new object[] { argumentos });
        }
    }
}
