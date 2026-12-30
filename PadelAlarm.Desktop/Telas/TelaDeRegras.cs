using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Como o app se comporta, por extenso. So leitura.</summary>
    internal sealed class TelaDeRegras : TelaBase
    {
        private const int LarguraDoTexto = 500;

        public TelaDeRegras(IMensageiro mensageiro, ModoEdicao modoEdicao)
            : base(mensageiro, modoEdicao)
        {
            AutoScroll = true;
            FlowLayoutPanel colunas = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
            colunas.Controls.Add(CriarColuna(
                CriarRegra(
                    Textos.RegraCadeadoAberto,
                    false,
                    Textos.RegraCadeadoAbertoTexto),
                CriarRegra(
                    Textos.RegraCadeadoFechado,
                    true,
                    Textos.RegraCadeadoFechadoTexto),
                CriarRegra(
                    Textos.RegraTemporario,
                    null,
                    Textos.RegraTemporarioTexto),
                CriarRegra(
                    Textos.RegraGravado,
                    null,
                    Textos.RegraGravadoTexto)));
            colunas.Controls.Add(CriarColuna(
                CriarRegra(
                    Textos.RegraAplicarATodos,
                    null,
                    Textos.RegraAplicarATodosTexto),
                CriarRegra(
                    Textos.RegraSobreposicao,
                    null,
                    Textos.RegraSobreposicaoTexto),
                CriarRegra(
                    Textos.RegraPeriodos,
                    null,
                    Textos.RegraPeriodosTexto),
                CriarRegra(
                    Textos.ModoEdicao,
                    null,
                    Textos.RegraModoEdicaoTexto),
                CriarRegra(
                    Textos.RegraFecharJanela,
                    null,
                    Textos.RegraFecharJanelaTexto),
                CriarRegra(
                    Textos.RegraAppFechado,
                    null,
                    Textos.RegraAppFechadoTexto)));
            Controls.Add(colunas);
        }

        private static FlowLayoutPanel CriarColuna(params Control[] regras)
        {
            FlowLayoutPanel coluna = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };
            coluna.Controls.AddRange(regras);
            return coluna;
        }

        /// <param name="cadeado">Desenha o cadeado ao lado do titulo: fechado, aberto ou nenhum.</param>
        private static Cartao CriarRegra(string titulo, bool? cadeado, string texto)
        {
            FlowLayoutPanel cabecalho = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Margin = new Padding(0, 0, 0, 4)
            };
            if (cadeado.HasValue)
            {
                Label simbolo = new Label { Size = new Size(26, 26), Margin = new Padding(0, 0, 4, 0) };
                simbolo.Paint += (remetente, argumentos) =>
                    DesenhoDeCadeado.Desenhar(argumentos.Graphics, simbolo.ClientRectangle, cadeado.Value);
                cabecalho.Controls.Add(simbolo);
            }

            cabecalho.Controls.Add(new Label
            {
                Text = titulo,
                AutoSize = true,
                Font = Aparencia.CriarFonteForte(11F),
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 0, 3, 0)
            });

            FlowLayoutPanel conteudo = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                MinimumSize = new Size(LarguraDoTexto + 10, 0),
                Location = new Point(16, 12)
            };
            conteudo.Controls.Add(cabecalho);
            conteudo.Controls.Add(new Label
            {
                Text = texto,
                AutoSize = true,
                MaximumSize = new Size(LarguraDoTexto, 0),
                Margin = new Padding(3, 0, 3, 0)
            });

            Cartao cartao = new Cartao
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0, 0, 16, 12),
                Margin = new Padding(0, 0, 14, 12),
                // Sem o prefixo, o cartao "Modo Edicao" teria o mesmo nome do botao do cabecalho.
                Name = "Regra" + Identificador.Criar(titulo),
                AccessibleName = titulo
            };
            cartao.Controls.Add(conteudo);
            return cartao;
        }
    }
}
