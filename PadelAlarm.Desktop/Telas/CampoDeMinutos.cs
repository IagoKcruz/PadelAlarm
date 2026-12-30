using System.Windows.Forms;
using PadelAlarm.Desktop.Controles;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Minutagem do pre-final, igual na tela global e no dialogo do bip.</summary>
    internal static class CampoDeMinutos
    {
        // Mesmos limites de ConfiguracaoBip.ValidarMinutosPreFinal, para o campo nem aceitar o que seria recusado.
        private const int Minimo = 1;
        private const int Maximo = 1439;

        public static CampoNumerico Criar(int minutos)
        {
            return new CampoNumerico
            {
                Minimum = Minimo,
                Maximum = Maximo,
                Value = minutos,
                Width = 64,
                AccessibleName = Textos.LeitorMinutosDoPreFinal,
                BorderStyle = BorderStyle.FixedSingle,

                // O WinForms reescala varias vezes a margem vertical deste controle; zerada, ela nao cresce.
                Margin = new Padding(3, 0, 3, 0)
            };
        }

        public static FlowLayoutPanel CriarLinha(CampoNumerico campo)
        {
            FlowLayoutPanel linha = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Margin = new Padding(0, 4, 0, 4)
            };
            linha.Controls.Add(CriarRotulo(Textos.MinutosAntesDoCampo));
            linha.Controls.Add(campo);
            linha.Controls.Add(CriarRotulo(Textos.MinutosDepoisDoCampo));
            return linha;
        }

        private static Label CriarRotulo(string texto)
        {
            return new Label { Text = texto, AutoSize = true, Anchor = AnchorStyles.Left };
        }
    }
}
