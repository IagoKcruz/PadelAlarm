using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Aviso do Modo Edicao, em cima de todas as abas, com o resultado da ultima acao ao lado.</summary>
    internal sealed class FaixaDeEdicao : TableLayoutPanel
    {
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
            AccessibleName = Textos.LeitorAvisoDeEdicao;

            Label titulo = new Label
            {
                Name = "AvisoDeEdicaoLigada",
                Text = Textos.EdicaoLigada,
                AutoSize = true,
                Font = Aparencia.CriarFonteForte(11F),
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, 16, 0)
            };

            // Sem AccessibleName: o nome lido pelo leitor de tela precisa ser o proprio texto.
            _resultado = new Label
            {
                Name = "ResultadoDaAcao",
                Text = Textos.EdicaoSemResultado,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0)
            };
            Controls.Add(titulo, 0, 0);
            Controls.Add(_resultado, 1, 0);
        }

        public void Mostrar(string resultado)
        {
            _resultado.Text = string.IsNullOrEmpty(resultado) ? Textos.EdicaoSemResultado : resultado;
        }
    }
}
