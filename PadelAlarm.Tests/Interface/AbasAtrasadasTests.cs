using System;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Bandeja;
using PadelAlarm.Desktop.Grade;
using PadelAlarm.Desktop.Telas;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    /// <summary>So a aba visivel acompanha cada mudanca; as outras se acertam ao abrir.</summary>
    public class AbasAtrasadasTests
    {
        private const int AbaDaGrade = 0;
        private const int AbaDoCadastro = 1;

        private readonly CenarioDaInterface _cenario = new CenarioDaInterface();

        [Fact]
        public void CadastroEscondidoEsperaEAbreEmDiaComAsMesmasMarcas()
        {
            NaJanela((janela, grade, cadastro) =>
            {
                janela.MostrarTela(AbaDoCadastro);
                Marcar(cadastro.Linhas.Last());
                Assert.Equal(new[] { false, true }, cadastro.Linhas.Select(linha => linha.Marcado));

                janela.MostrarTela(AbaDaGrade);
                LinhaDoCadastro[] linhas = cadastro.Linhas.ToArray();
                ItemDoCadastro antigo = linhas[0].Item;
                _cenario.Base.Grade.AplicarBip(
                    _cenario.Base.Primeiro, DiaDaSemana.Terca, new AlteracaoDeBip(minutosPreFinal: 25));
                Assert.Same(antigo, linhas[0].Item);

                janela.MostrarTela(AbaDoCadastro);
                Assert.Equal(linhas, cadastro.Linhas);
                Assert.Contains("pré-final 25 min", linhas[0].Item.Dias);
                Assert.Equal(new[] { false, true }, cadastro.Linhas.Select(linha => linha.Marcado));

                // Horario novo chegando com a aba escondida: ele vem marcado e a escolha feita antes continua.
                janela.MostrarTela(AbaDaGrade);
                _cenario.Base.Grade.AdicionarHorario(CenarioDeGrade.Hora("10:00"), CenarioDeGrade.Hora("11:15"));
                janela.MostrarTela(AbaDoCadastro);
                Assert.Equal(new[] { false, true, true }, cadastro.Linhas.Select(linha => linha.Marcado));
            });
        }

        [Fact]
        public void DesligarAEdicaoComOCadastroEscondidoDesfazAsMarcas()
        {
            NaJanela((janela, grade, cadastro) =>
            {
                janela.MostrarTela(AbaDoCadastro);
                Marcar(cadastro.Linhas.Last());
                janela.MostrarTela(AbaDaGrade);
                _cenario.Base.Grade.DesativarDia(DiaDaSemana.Terca);
                janela.ModoEdicao.Desligar();

                janela.MostrarTela(AbaDoCadastro);
                Assert.DoesNotContain(cadastro.Linhas, linha => linha.Marcado);
            });
        }

        [Fact]
        public void GradeEscondidaAbreEmDia()
        {
            NaJanela((janela, grade, cadastro) =>
            {
                AlvoDaMatriz final = new AlvoDaMatriz(ElementoDaMatriz.BipFinal, 0, DiaDaSemana.Terca);
                janela.MostrarTela(AbaDoCadastro);
                _cenario.Base.Grade.DesativarDia(DiaDaSemana.Terca);
                Assert.Equal(CheckState.Checked, grade.Matriz.ObterMarcacao(final));

                janela.MostrarTela(AbaDaGrade);
                Assert.Equal(CheckState.Unchecked, grade.Matriz.ObterMarcacao(final));
            });
        }

        private static void Marcar(LinhaDoCadastro linha)
        {
            linha.Marcado = true;
        }

        private void NaJanela(Action<JanelaPrincipal, TelaDeGrade, TelaDeCadastro> teste)
        {
            ThreadDeTela.Executar(() =>
            {
                using (AplicativoNaBandeja aplicativo = _cenario.CriarAplicativo())
                {
                    aplicativo.Iniciar();
                    JanelaPrincipal janela = aplicativo.Janela;
                    janela.ModoEdicao.Ligar();
                    teste(janela, Achar<TelaDeGrade>(janela), Achar<TelaDeCadastro>(janela));
                }
            });
        }

        private static T Achar<T>(Control pai)
            where T : Control
        {
            return pai.Controls.Cast<Control>().Select(filho => filho as T ?? Achar<T>(filho)).FirstOrDefault(achado => achado != null);
        }
    }
}
