using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>
    /// Fontes, pinceis e canetas de uma matriz, com as medidas que saem da fonte, e os tracos que todo desenho dela usa.
    /// Um por controle, nunca estatico: o GDI+ nao aceita o mesmo objeto em duas threads.
    /// </summary>
    internal sealed class RecursosDaMatriz : IDisposable
    {
        public PinceisECanetas Tintas { get; } = new PinceisECanetas();

        public Font FonteForte { get; private set; }

        public Font FontePequena { get; private set; }

        public Font FonteDoHorario { get; private set; }

        public int AlturaDaFonte { get; private set; }

        /// <summary>Do maior texto de checkbox.</summary>
        public int LarguraDoRotulo { get; private set; }

        /// <summary>Refaz tudo a partir da fonte da matriz, que continua sendo dela.</summary>
        public void Usar(Font fonte)
        {
            DescartarFontes();
            FonteForte = Aparencia.CriarFonteForte(fonte.SizeInPoints);
            FontePequena = new Font(fonte.FontFamily, fonte.SizeInPoints * 0.85F);
            FonteDoHorario = Aparencia.CriarFonteForte(fonte.SizeInPoints * 1.15F);
            LarguraDoRotulo = MarcacaoDaCelula.CheckBoxes.Max(elemento => TextRenderer.MeasureText(
                MarcacaoDaCelula.ObterRotulo(elemento), fonte, Size.Empty, TextFormatFlags.NoPadding).Width);
            AlturaDaFonte = fonte.Height;

            // A espessura das canetas acompanha a fonte: as do tamanho antigo nao servem mais.
            Tintas.Limpar();
        }

        public void Desenhar(Graphics graphics, Rectangle area, float raio, Color fundo, Color borda)
        {
            Formas.Desenhar(graphics, area, raio, Tintas.ObterPincel(fundo), Tintas.ObterCaneta(borda));
        }

        public void Preencher(Graphics graphics, Color cor, Rectangle area)
        {
            graphics.FillRectangle(Tintas.ObterPincel(cor), area);
        }

        public void DesenharDivisoria(Graphics graphics, Rectangle area)
        {
            graphics.DrawLine(
                Tintas.ObterCaneta(Aparencia.Linha), area.X, area.Bottom - 1, area.Right - 1, area.Bottom - 1);
        }

        public static void DesenharCentralizado(Graphics graphics, string texto, Font fonte, Color cor, Rectangle area)
        {
            TextRenderer.DrawText(
                graphics,
                texto,
                fonte,
                area,
                cor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding
                    | TextFormatFlags.EndEllipsis);
        }

        public void Dispose()
        {
            Tintas.Dispose();
            DescartarFontes();
        }

        private void DescartarFontes()
        {
            FonteForte?.Dispose();
            FontePequena?.Dispose();
            FonteDoHorario?.Dispose();
        }
    }
}
