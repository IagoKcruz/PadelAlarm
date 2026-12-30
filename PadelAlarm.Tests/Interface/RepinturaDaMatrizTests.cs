using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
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

        private void Mostrar(MatrizDaGrade matriz)
        {
            matriz.Mostrar(
                new MontadorDaMatriz(_cenario.Base.Configuracao, _cenario.Base.Grade).Montar(), DiaDaSemana.Segunda, null);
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
