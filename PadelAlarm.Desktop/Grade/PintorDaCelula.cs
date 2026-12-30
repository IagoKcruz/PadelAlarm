using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>
    /// Uma celula (horario x dia): fundo, faixa do horario proprio, checkboxes, cadeado e 3 pontinhos. O que ela mostra de
    /// um estado tem de ser comparado em AreaAlterada.
    /// </summary>
    internal sealed class PintorDaCelula
    {
        // Guardados aqui para a pintura nao ler recurso.
        private static readonly string LegendaFechado = Textos.GradeCadeadoFechado;
        private static readonly string LegendaTemporario = Textos.GradeAlteracaoTemporaria;

        private readonly RecursosDaMatriz _recursos;

        public PintorDaCelula(RecursosDaMatriz recursos)
        {
            _recursos = recursos;
        }

        /// <param name="fonte">A da matriz, para os rotulos dos checkboxes.</param>
        /// <param name="menuSobMouse">So vale com a edicao ligada: quem chama ja conta isso.</param>
        public void Desenhar(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            int linha,
            DiaDaSemana dia,
            EstadoDaCelula estado,
            Font fonte,
            bool editavel,
            bool menuSobMouse)
        {
            if (estado.CadeadoFechado || estado.PossuiAlteracao || estado.DifereDoMolde)
            {
                Color fundoAberto = estado.PossuiAlteracao ? Aparencia.FundoTemporario : Color.White;
                Color bordaDoCadeado = estado.CadeadoFechado ? Aparencia.BordaTravada : Aparencia.BordaTemporaria;
                _recursos.Desenhar(
                    graphics,
                    geometria.ObterFundoDaCelula(linha, dia),
                    geometria.Escalar(7),
                    estado.CadeadoFechado ? Aparencia.FundoTravado : fundoAberto,
                    estado.DifereDoMolde ? Aparencia.Proprio : bordaDoCadeado);
            }

            if (estado.DifereDoMolde)
            {
                DesenharFaixa(graphics, geometria, geometria.ObterFaixa(linha, dia), estado);
            }

            foreach (ElementoDaMatriz elemento in MarcacaoDaCelula.CheckBoxes)
            {
                DesenharCheckBox(
                    graphics, geometria, geometria.ObterCheckBox(linha, dia, elemento), elemento, estado, fonte);
            }

            DesenharCadeado(graphics, geometria, geometria.ObterCadeado(linha, dia), estado);
            DesenharMenu(graphics, geometria, geometria.ObterMenu(linha, dia), editavel, menuSobMouse);
        }

        private void DesenharMenu(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            Rectangle area,
            bool editavel,
            bool sobMouse)
        {
            if (sobMouse)
            {
                _recursos.Desenhar(graphics, area, geometria.Escalar(6), Aparencia.Linha, Aparencia.Contorno);
            }

            SmoothingMode anterior = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float ponto = geometria.Escalar(4);
            SolidBrush pincel = _recursos.Tintas.ObterPincel(editavel ? Aparencia.Texto : Aparencia.Destravado);
            for (int indice = -1; indice <= 1; indice++)
            {
                graphics.FillEllipse(
                    pincel,
                    area.X + ((area.Width - ponto) / 2),
                    area.Y + ((area.Height - ponto) / 2) + (indice * ponto * 1.6F),
                    ponto,
                    ponto);
            }

            graphics.SmoothingMode = anterior;
        }

        private void DesenharFaixa(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            Rectangle area,
            EstadoDaCelula estado)
        {
            _recursos.Desenhar(graphics, area, geometria.Escalar(7), Aparencia.Proprio, Aparencia.Proprio);
            IReadOnlyList<string> textos = TextoDaCelula.ObterFaixa(estado);
            string texto = textos.FirstOrDefault(candidato =>
                    TextRenderer.MeasureText(candidato, _recursos.FonteForte, Size.Empty, TextFormatFlags.NoPadding).Width
                        <= area.Width - geometria.Escalar(8))
                ?? textos.Last();
            RecursosDaMatriz.DesenharCentralizado(graphics, texto, _recursos.FonteForte, Color.White, area);
        }

        private void DesenharCheckBox(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            Rectangle area,
            ElementoDaMatriz elemento,
            EstadoDaCelula estado,
            Font fonte)
        {
            CheckState marcacao = MarcacaoDaCelula.Obter(elemento, estado.Configuracao);
            int lado = geometria.Escalar(14);
            Rectangle caixa = new Rectangle(area.X + 2, area.Y + ((area.Height - lado) / 2), lado, lado);
            DesenhoDeCheckBox.Desenhar(graphics, caixa, marcacao, _recursos.Tintas);

            bool naoToca = elemento == ElementoDaMatriz.BipPreFinal
                && AvisosDaConfiguracao.PreFinalNaoCabe(estado.Horario, estado.Configuracao);
            Color corNormal = marcacao == CheckState.Unchecked ? Aparencia.TextoSecundario : Aparencia.Texto;
            int margem = geometria.Escalar(4);
            Rectangle texto = Rectangle.FromLTRB(caixa.Right + margem, area.Y, area.Right, area.Bottom);
            TextRenderer.DrawText(
                graphics,
                MarcacaoDaCelula.ObterRotulo(elemento),
                fonte,
                texto,
                naoToca ? Aparencia.Perigo : corNormal,
                TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private void DesenharCadeado(
            Graphics graphics,
            GeometriaDaMatriz geometria,
            Rectangle area,
            EstadoDaCelula estado)
        {
            bool comLegenda = !geometria.Estreita && (estado.CadeadoFechado || estado.PossuiAlteracao);
            int altura = geometria.Escalar(estado.CadeadoFechado ? 28 : 24);

            // Aberto ele e mais largo, por causa da haste que sai para o lado.
            altura = Math.Min(altura, area.Width * 20 / (estado.CadeadoFechado ? 15 : 23));
            int topo = comLegenda ? geometria.Escalar(10) : (area.Height - altura) / 2;
            Rectangle simbolo = new Rectangle(area.X, area.Y + topo, area.Width, altura);
            DesenhoDeCadeado.Desenhar(graphics, simbolo, estado.CadeadoFechado, _recursos.Tintas);

            if (!comLegenda)
            {
                return;
            }

            // A legenda e um pouco mais larga que o cadeado; ha folga dos dois lados.
            int folga = geometria.Escalar(6);
            Rectangle texto = Rectangle.FromLTRB(
                area.X - folga, simbolo.Bottom, area.Right + geometria.Escalar(3), area.Bottom - geometria.Escalar(5));
            RecursosDaMatriz.DesenharCentralizado(
                graphics,
                estado.CadeadoFechado ? LegendaFechado : LegendaTemporario,
                _recursos.FontePequena,
                estado.CadeadoFechado ? Aparencia.Travado : Aparencia.TextoTemporario,
                texto);
        }
    }
}
