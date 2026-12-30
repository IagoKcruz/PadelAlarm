using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>
    /// Desenha a matriz: as linhas que o recorte alcanca, o aviso de grade vazia e o cabecalho por cima. Nao guarda
    /// situacao nenhuma: recebe tudo a cada pintura.
    /// </summary>
    internal sealed class PintorDaMatriz
    {
        // Guardados aqui para a pintura nao ler recurso.
        private static readonly string TextoSemHorarios = Textos.GradeSemHorarios;
        private static readonly string TextoNaoReplicado = Textos.GradeHorarioNaoReplicado;
        private static readonly string TextoNaoToca = Textos.GradeDiaNaoToca;
        private static readonly string TextoEmAndamento = Textos.GradeHorarioEmAndamento;

        private readonly RecursosDaMatriz _recursos;
        private readonly PintorDaCelula _celula;
        private readonly PintorDoCabecalho _cabecalho;

        public PintorDaMatriz(RecursosDaMatriz recursos)
        {
            _recursos = recursos;
            _celula = new PintorDaCelula(recursos);
            _cabecalho = new PintorDoCabecalho(recursos);
        }

        /// <param name="area">A da matriz inteira.</param>
        /// <param name="fonte">A da matriz.</param>
        /// <param name="realcado">A parte sob o mouse, ou null. So com a edicao ligada.</param>
        public void Pintar(
            Graphics graphics,
            Rectangle recorte,
            GeometriaDaMatriz geometria,
            ConteudoDaMatriz conteudo,
            Rectangle area,
            Font fonte,
            bool editavel,
            AlvoDaMatriz realcado)
        {
            for (int linha = 0; linha < conteudo.Linhas.Count; linha++)
            {
                // A folga e do contorno do horario em andamento, que passa um pixel da linha.
                Rectangle horario = Rectangle.Inflate(geometria.ObterHorario(linha), 0, 1);
                if (horario.Bottom > Math.Max(geometria.AlturaDoCabecalho, recorte.Y)
                    && horario.Y < Math.Min(area.Height, recorte.Bottom))
                {
                    DesenharLinha(graphics, geometria, conteudo, linha, recorte, fonte, editavel, realcado);
                }
            }

            if (conteudo.Linhas.Count == 0)
            {
                TextRenderer.DrawText(
                    graphics,
                    TextoSemHorarios,
                    fonte,
                    area,
                    Aparencia.TextoSecundario,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            }

            // Por ultimo, para cobrir a linha que estiver passando por baixo na rolagem.
            if (recorte.Y < geometria.AlturaDoCabecalho)
            {
                _cabecalho.Desenhar(graphics, geometria, conteudo, recorte, area.Width, editavel, realcado);
            }
        }

        private void DesenharLinha(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            ConteudoDaMatriz conteudo,
            int linha,
            Rectangle recorte,
            Font fonte,
            bool editavel,
            AlvoDaMatriz realcado)
        {
            LinhaDaMatriz dados = conteudo.Linhas[linha];
            Rectangle faixa = new Rectangle(
                0, geometria.ObterHorario(linha).Y, geometria.ObterSemana(linha).Right, geometria.ObterHorario(linha).Height);
            bool emAndamento = conteudo.EstaEmAndamento(linha);
            _recursos.Preencher(
                graphics,
                emAndamento ? Aparencia.FundoLigado : Aparencia.FundoDeHoje,
                emAndamento ? faixa : geometria.ObterCelula(linha, conteudo.Hoje));
            _recursos.DesenharDivisoria(graphics, faixa);
            if (geometria.ObterHorario(linha).IntersectsWith(recorte))
            {
                DesenharHorario(graphics, geometria, linha, dados, emAndamento);
            }

            if (dados.NaoToca)
            {
                Rectangle semana = Rectangle.Inflate(
                    geometria.ObterSemana(linha), -geometria.Escalar(3), -geometria.Escalar(6));
                DesenharAviso(
                    graphics,
                    geometria,
                    semana,
                    TextoNaoReplicado);
                return;
            }

            foreach (DiaDaSemana dia in Calendario.DiasDaSemana
                .Where(dia => geometria.ObterCelula(linha, dia).IntersectsWith(recorte)))
            {
                EstadoDaCelula estado = dados.Estados[dia];
                if (estado == null)
                {
                    DesenharAviso(graphics, geometria, geometria.ObterFundoDaCelula(linha, dia), TextoNaoToca);
                }
                else
                {
                    bool menuSobMouse = realcado != null
                        && realcado.EhIgual(new AlvoDaMatriz(ElementoDaMatriz.Menu, linha, dia));
                    _celula.Desenhar(graphics, geometria, linha, dia, estado, fonte, editavel, menuSobMouse);
                }
            }

            if (emAndamento)
            {
                // Por cima: o cadeado e a alteracao temporaria continuam com as cores deles por baixo.
                Formas.Contornar(
                    graphics,
                    geometria.ObterCelula(linha, conteudo.Atual.Dia),
                    geometria.Escalar(8),
                    _recursos.Tintas.ObterCaneta(Aparencia.Ligado, geometria.Escalar(3)));
            }
        }

        private void DesenharAviso(Graphics graphics, GeometriaDaMatriz geometria, Rectangle area, string texto)
        {
            _recursos.Desenhar(graphics, area, geometria.Escalar(7), Aparencia.FundoDeAviso, Aparencia.BordaDeAviso);
            RecursosDaMatriz.DesenharCentralizado(graphics, texto, _recursos.FonteForte, Aparencia.TextoDeAviso, area);
        }

        /// <summary>So identifica a linha; o cadastro fica na aba propria.</summary>
        private void DesenharHorario(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            int linha,
            LinhaDaMatriz dados,
            bool emAndamento)
        {
            Rectangle area = geometria.ObterHorario(linha);
            if (emAndamento)
            {
                DesenharHorarioEmAndamento(graphics, geometria, area, dados);
                return;
            }

            TextRenderer.DrawText(
                graphics,
                dados.Horario.ToString(),
                _recursos.FonteDoHorario,
                Rectangle.FromLTRB(area.X + geometria.Escalar(6), area.Y, area.Right, area.Bottom),
                Aparencia.Texto,
                TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter);
        }

        private void DesenharHorarioEmAndamento(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            Rectangle area,
            LinhaDaMatriz dados)
        {
            Rectangle fundo = Rectangle.Inflate(area, -geometria.Escalar(2), -geometria.Escalar(4));
            _recursos.Desenhar(graphics, fundo, geometria.Escalar(7), Aparencia.Ligado, Aparencia.Ligado);
            int meio = fundo.Y + (fundo.Height / 2);
            int altura = geometria.Escalar(21);
            RecursosDaMatriz.DesenharCentralizado(
                graphics,
                dados.Horario.ToString(),
                _recursos.FonteDoHorario,
                Color.White,
                new Rectangle(fundo.X, meio - altura, fundo.Width, altura));
            RecursosDaMatriz.DesenharCentralizado(
                graphics, TextoEmAndamento, _recursos.FonteForte, Color.White, new Rectangle(fundo.X, meio, fundo.Width, altura));
        }
    }
}
