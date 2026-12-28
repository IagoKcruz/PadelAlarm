using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Aviso do Modo Edicao, em cima de todas as abas, com o resultado da ultima acao ao lado.</summary>
    internal sealed class FaixaDeEdicao : TableLayoutPanel
    {
        private const string TextoSemResultado = "Cada clique muda a configuração. Desligue quando terminar.";

        private readonly Label _resultado;

        public FaixaDeEdicao()
        {
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = Aparencia.Edicao;
            ForeColor = Aparencia.TextoSobreEdicao;
            Padding = new Padding(20, 7, 20, 7);
            ColumnCount = 2;
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Name = "FaixaDeEdicao";
            AccessibleName = "Aviso do Modo Edição";

            Label titulo = new Label
            {
                Name = "AvisoDeEdicaoLigada",
                Text = "MODO EDIÇÃO LIGADO",
                AutoSize = true,
                Font = Aparencia.CriarFonteForte(11F),
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, 16, 0)
            };

            // Sem AccessibleName: o nome lido pelo leitor de tela precisa ser o proprio texto.
            _resultado = new Label
            {
                Name = "ResultadoDaAcao",
                Text = TextoSemResultado,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0)
            };
            Controls.Add(titulo, 0, 0);
            Controls.Add(_resultado, 1, 0);
        }

        public void Mostrar(string resultado)
        {
            _resultado.Text = string.IsNullOrEmpty(resultado) ? TextoSemResultado : resultado;
        }
    }
}
