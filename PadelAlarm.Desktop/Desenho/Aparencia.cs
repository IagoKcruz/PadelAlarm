using System.Drawing;
using System.Windows.Forms;

namespace PadelAlarm.Desktop.Desenho
{
    internal static class Aparencia
    {
        /// <summary>Tamanho medio da Segoe UI 9 a 96 DPI, base de todas as medidas em pixels das telas.</summary>
        public static readonly SizeF DimensoesDaFonte = new SizeF(7F, 15F);

        public static readonly Color Texto = Color.FromArgb(33, 37, 41);
        public static readonly Color TextoSecundario = Color.FromArgb(95, 104, 113);
        public static readonly Color Linha = Color.FromArgb(206, 212, 218);
        public static readonly Color FundoDoCabecalho = Color.FromArgb(38, 50, 56);
        public static readonly Color FundoDeHoje = Color.FromArgb(0, 105, 92);
        public static readonly Color FundoDesativado = Color.FromArgb(120, 124, 128);
        public static readonly Color FundoTravado = Color.FromArgb(255, 213, 128);
        public static readonly Color FundoTemporario = Color.FromArgb(214, 233, 252);
        public static readonly Color FundoDeAviso = Color.FromArgb(255, 243, 205);
        public static readonly Color TextoDeAviso = Color.FromArgb(122, 77, 0);
        public static readonly Color Travado = Color.FromArgb(178, 24, 24);
        public static readonly Color Destravado = Color.FromArgb(140, 150, 160);
        public static readonly Color Ligado = Color.FromArgb(27, 122, 61);

        public static Font CriarFonte()
        {
            return new Font("Segoe UI", 9F);
        }

        public static Button CriarBotao(string texto)
        {
            return new Button
            {
                Text = texto,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(88, 30),
                Padding = new Padding(8, 0, 8, 0),
                BackColor = SystemColors.Control,
                UseVisualStyleBackColor = true
            };
        }
    }
}
