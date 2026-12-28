using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Controles
{
    internal sealed class RenderizadorDeMenu : ToolStripProfessionalRenderer
    {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.Clear(Color.White);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen borda = new Pen(Aparencia.Contorno))
            {
                e.Graphics.DrawRectangle(borda, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            }
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Selected && e.Item.Enabled)
            {
                Rectangle area = new Rectangle(4, 1, e.Item.Width - 8, e.Item.Height - 2);
                Formas.Desenhar(e.Graphics, area, 5, Aparencia.FundoSuave, Aparencia.FundoSuave);
            }
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using (Pen linha = new Pen(Aparencia.Linha))
            {
                e.Graphics.DrawLine(linha, 8, e.Item.Height / 2, e.Item.Width - 8, e.Item.Height / 2);
            }
        }
    }
}
