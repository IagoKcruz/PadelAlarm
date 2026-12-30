using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>As pecas que os cartoes da configuracao geral tem em comum: secao, linha, explicacao e lista.</summary>
    internal static class PecasDaConfiguracao
    {
        public static ComboBox CriarLista(string nome)
        {
            return new ListaSuspensa { Width = 310, Anchor = AnchorStyles.Left, AccessibleName = nome };
        }

        public static Label CriarExplicacao(string texto)
        {
            return new Label
            {
                Text = texto,
                AutoSize = true,
                MaximumSize = new Size(420, 0),
                ForeColor = Aparencia.TextoSecundario,
                Margin = new Padding(3, 3, 3, 6)
            };
        }

        public static FlowLayoutPanel CriarLinha(params Control[] controles)
        {
            FlowLayoutPanel linha = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Margin = new Padding(0)
            };
            linha.Controls.AddRange(controles);
            return linha;
        }

        /// <summary>Poe o titulo, a explicacao e os controles dentro do cartao, que ainda deve estar vazio.</summary>
        public static Cartao MontarSecao(Cartao secao, string titulo, string descricao, params Control[] controles)
        {
            FlowLayoutPanel conteudo = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                MinimumSize = new Size(450, 0),
                Location = new Point(18, 16)
            };
            conteudo.Controls.Add(new Label
            {
                Text = titulo,
                AutoSize = true,
                Font = Aparencia.CriarFonteForte(11F),
                Margin = new Padding(3, 0, 3, 0)
            });
            conteudo.Controls.Add(CriarExplicacao(descricao));
            conteudo.Controls.AddRange(controles);
            secao.AutoSize = true;
            secao.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            secao.Padding = new Padding(0, 0, 18, 14);
            secao.Margin = new Padding(0, 0, 14, 14);
            secao.Controls.Add(conteudo);
            return secao;
        }

        public static void Preencher(ComboBox lista, EscolhaDeLista escolha)
        {
            // Refazer a lista a cada gravacao fecharia o menu que o usuario pode estar usando.
            if (!lista.Items.Cast<OpcaoDeLista>().Select(opcao => opcao.Texto)
                .SequenceEqual(escolha.Opcoes.Select(opcao => opcao.Texto)))
            {
                lista.Items.Clear();
                lista.Items.AddRange(escolha.Opcoes.ToArray<object>());
            }

            lista.SelectedIndex = escolha.Selecionada;
        }

        public static string ObterSelecionado(ComboBox lista)
        {
            return ((OpcaoDeLista)lista.SelectedItem).Valor;
        }
    }
}
