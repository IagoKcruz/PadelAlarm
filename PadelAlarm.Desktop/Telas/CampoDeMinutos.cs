using System.Windows.Forms;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Minutagem do pre-final, igual na tela global e na do horario.</summary>
    internal static class CampoDeMinutos
    {
        // Mesmos limites de ConfiguracaoBip.ValidarMinutosPreFinal, para o campo nem aceitar o que seria recusado.
        private const int Minimo = 1;
        private const int Maximo = 1439;

        public static NumericUpDown Criar(int minutos)
        {
            return new NumericUpDown
            {
                Minimum = Minimo,
                Maximum = Maximo,
                Value = minutos,
                Width = 64,
                BorderStyle = BorderStyle.FixedSingle,

                // O WinForms reescala varias vezes a margem vertical deste controle; zerada, ela nao cresce.
                Margin = new Padding(3, 0, 3, 0)
            };
        }

        public static FlowLayoutPanel CriarLinha(NumericUpDown campo)
        {
            FlowLayoutPanel linha = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Margin = new Padding(0, 4, 0, 4)
            };
            linha.Controls.Add(CriarRotulo("Tocar"));
            linha.Controls.Add(campo);
            linha.Controls.Add(CriarRotulo("minutos antes do fim"));
            return linha;
        }

        private static Label CriarRotulo(string texto)
        {
            return new Label { Text = texto, AutoSize = true, Anchor = AnchorStyles.Left };
        }
    }
}
