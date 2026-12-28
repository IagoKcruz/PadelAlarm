using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Telas
{
    internal sealed class LegendaDaGrade : FlowLayoutPanel
    {
        public LegendaDaGrade()
        {
            AutoSize = true;
            Padding = new Padding(0, 8, 0, 0);
            ForeColor = Aparencia.TextoSecundario;
            Adicionar(true, "Fechado: fica assim até você clicar no cadeado de novo.");
            Adicionar(false, "Aberto: a alteração some quando o dia acaba.");
        }

        private void Adicionar(bool fechado, string texto)
        {
            Label simbolo = new Label { Size = new Size(22, 22), Margin = new Padding(3, 0, 0, 0) };
            simbolo.Paint += (remetente, argumentos) =>
                DesenhoDeCadeado.Desenhar(argumentos.Graphics, simbolo.ClientRectangle, fechado);

            // Simbolo e texto juntos em um painel, para nao se separarem quando a legenda quebra de linha.
            FlowLayoutPanel item = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Margin = new Padding(0)
            };
            item.Controls.Add(simbolo);
            item.Controls.Add(new Label
            {
                Text = texto,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(4, 0, 20, 0)
            });
            Controls.Add(item);
        }
    }
}
