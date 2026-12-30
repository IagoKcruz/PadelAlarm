using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>O alto da matriz: o nome de cada dia e os botoes de desativar o dia, a manha e a tarde.</summary>
    internal sealed class PintorDoCabecalho
    {
        // Guardados aqui para a pintura nao ler recurso.
        private static readonly string TituloDosHorarios = Textos.GradeColunaHorario;
        private static readonly string ModeloDoDiaDeHoje = Textos.GradeDiaDeHoje;

        private readonly RecursosDaMatriz _recursos;

        public PintorDoCabecalho(RecursosDaMatriz recursos)
        {
            _recursos = recursos;
        }

        /// <param name="largura">A da matriz inteira, que cobre tambem o alto da barra de rolagem.</param>
        /// <param name="realcado">A parte sob o mouse, ou null. So com a edicao ligada.</param>
        public void Desenhar(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            ConteudoDaMatriz conteudo,
            Rectangle recorte,
            int largura,
            bool editavel,
            AlvoDaMatriz realcado)
        {
            Rectangle faixa = new Rectangle(0, 0, largura, geometria.AlturaDoCabecalho);
            _recursos.Preencher(graphics, Color.White, faixa);
            Rectangle canto = new Rectangle(
                geometria.Escalar(6), 0, geometria.LarguraDosHorarios, geometria.AlturaDoCabecalho);
            TextRenderer.DrawText(
                graphics,
                TituloDosHorarios,
                _recursos.FonteForte,
                canto,
                Aparencia.TextoSecundario,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            foreach (DiaDaSemana dia in Calendario.DiasDaSemana
                .Where(dia => geometria.ObterCabecalho(dia).IntersectsWith(recorte)))
            {
                DesenharDia(graphics, geometria, conteudo, dia, editavel, realcado);
            }

            _recursos.DesenharDivisoria(graphics, faixa);
        }

        private void DesenharDia(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            ConteudoDaMatriz conteudo,
            DiaDaSemana dia,
            bool editavel,
            AlvoDaMatriz realcado)
        {
            bool diaDesativado = conteudo.Cabecalho.EstaDesativado(dia, ElementoDaMatriz.Dia);
            bool hoje = dia == conteudo.Hoje;
            if (diaDesativado || hoje)
            {
                Rectangle area = geometria.ObterCabecalho(dia);
                Rectangle fundo = Rectangle.FromLTRB(
                    area.X + geometria.Escalar(1), 0, area.Right - geometria.Escalar(1), area.Bottom - geometria.Escalar(2));
                Color cor = diaDesativado ? Aparencia.Linha : Aparencia.FundoLigado;
                _recursos.Desenhar(graphics, fundo, geometria.Escalar(7), cor, cor);
            }

            Color corAtiva = hoje ? Aparencia.LigadoSobMouse : Aparencia.Texto;
            RecursosDaMatriz.DesenharCentralizado(
                graphics,
                hoje ? Modelo.Preencher(ModeloDoDiaDeHoje, NomesDeDias.Obter(dia)) : NomesDeDias.Obter(dia),
                _recursos.FonteForte,
                diaDesativado ? Aparencia.TextoSecundario : corAtiva,
                geometria.ObterNomeDoDia(dia));

            foreach (ElementoDaMatriz elemento in BotaoDoCabecalho.Todos)
            {
                bool desativado = conteudo.Cabecalho.EstaDesativado(dia, elemento);
                bool sobMouse = realcado != null && realcado.EhIgual(new AlvoDaMatriz(elemento, -1, dia));
                Rectangle botao = geometria.ObterBotaoDoCabecalho(dia, elemento);
                DesenharBotao(graphics, geometria, botao, elemento, desativado, editavel, sobMouse);
            }
        }

        private void DesenharBotao(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            Rectangle area,
            ElementoDaMatriz elemento,
            bool desativado,
            bool editavel,
            bool sobMouse)
        {
            if (editavel || desativado)
            {
                Color fundoAtivo = sobMouse ? Aparencia.FundoSuave : Color.White;
                _recursos.Desenhar(
                    graphics,
                    area,
                    geometria.Escalar(5),
                    desativado ? Aparencia.FundoTravado : fundoAtivo,
                    desativado ? Aparencia.BordaTravada : Aparencia.Contorno);
            }

            Color textoAtivo = editavel ? Aparencia.Texto : Aparencia.TextoSecundario;
            RecursosDaMatriz.DesenharCentralizado(
                graphics,
                BotaoDoCabecalho.ObterTexto(elemento, desativado, editavel),
                _recursos.FontePequena,
                desativado ? Aparencia.Travado : textoAtivo,
                area);
        }
    }
}
