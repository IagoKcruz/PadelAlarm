using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Telas;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class AcessoDaMatrizTests
    {
        private readonly CenarioDaInterface _cenario = new CenarioDaInterface();

        [Fact]
        public void CadaParteTemNomeUnicoPapelELimites()
        {
            ComMatriz(true, tela =>
            {
                List<AccessibleObject> filhos = Filhos(tela);

                // 7 dias x 3 botoes, e por horario: o rotulo e 7 celulas de 5 partes.
                Assert.Equal(21 + (2 * 36), filhos.Count);
                Assert.Equal(filhos.Count, filhos.Select(filho => filho.Name).Distinct().Count());
                Assert.All(filhos, filho => Assert.False(filho.Bounds.IsEmpty));
                Assert.Equal(AccessibleRole.CheckButton, Filho(tela, "Terça 06:00-07:15, cadeado").Role);
                Assert.Equal(AccessibleRole.PushButton, Filho(tela, "Terça 06:00-07:15, opções").Role);
                Assert.Equal(AccessibleRole.CheckButton, Filho(tela, "Terça, desativar manhã").Role);
            });
        }

        [Fact]
        public void EstadoAcompanhaAGrade()
        {
            ComMatriz(true, tela =>
            {
                AccessibleObject todos = Filho(tela, "Terça 06:00-07:15, todos os bips");
                Assert.Equal(AccessibleStates.Checked, todos.State & AccessibleStates.Checked);

                Filho(tela, "Terça 06:00-07:15, bip final").DoDefaultAction();
                Assert.Equal(AccessibleStates.Mixed, todos.State & AccessibleStates.Mixed);

                AccessibleObject cadeado = Filho(tela, "Terça 06:00-07:15, cadeado");
                cadeado.DoDefaultAction();
                Assert.Equal(AccessibleStates.Checked, cadeado.State & AccessibleStates.Checked);
                Assert.Contains("Cadeado fechado", cadeado.Description);

                AccessibleObject manha = Filho(tela, "Quarta, desativar manhã");
                manha.DoDefaultAction();
                Assert.Equal(AccessibleStates.Checked, manha.State & AccessibleStates.Checked);
            });

            Assert.True(_cenario.Estado(DiaDaSemana.Terca).CadeadoFechado);
            Assert.False(_cenario.Estado(DiaDaSemana.Quarta).Configuracao.FinalLigado);
        }

        [Fact]
        public void ComOModoDesligadoAAcaoNaoFazNada()
        {
            int gravacoes = _cenario.Base.Repository.QuantidadeDeGravacoes;
            ComMatriz(false, tela => Filhos(tela).ForEach(filho => filho.DoDefaultAction()));
            Assert.Equal(gravacoes, _cenario.Base.Repository.QuantidadeDeGravacoes);
        }

        [Fact]
        public void PontoNaTelaEncontraAParte()
        {
            ComMatriz(true, tela =>
            {
                AccessibleObject cadeado = Filho(tela, "Sexta 07:15-08:30, cadeado");
                Rectangle area = cadeado.Bounds;
                Assert.Same(
                    cadeado,
                    tela.Matriz.AccessibilityObject.HitTest(area.X + (area.Width / 2), area.Y + (area.Height / 2)));
            });
        }

        private static List<AccessibleObject> Filhos(TelaDeGrade tela)
        {
            AccessibleObject matriz = tela.Matriz.AccessibilityObject;
            return Enumerable.Range(0, matriz.GetChildCount()).Select(matriz.GetChild).ToList();
        }

        private static AccessibleObject Filho(TelaDeGrade tela, string nome)
        {
            return Filhos(tela).Single(filho => filho.Name == nome);
        }

        private void ComMatriz(bool editando, Action<TelaDeGrade> acao)
        {
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade(editando))
                {
                    tela.Size = new Size(1240, 600);
                    tela.CreateControl();
                    IntPtr identificador = tela.Matriz.Handle;
                    acao(tela);
                }
            });
        }
    }
}
