using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Desktop.Telas;

namespace PadelAlarm.Desktop.Mensagens
{
    internal sealed class DialogoDeMensagem : DialogoBase
    {
        /// <param name="opcoes">Um botao para cada; o primeiro responde ao Enter.</param>
        public DialogoDeMensagem(string texto, bool permiteCancelar, params string[] opcoes)
        {
            SuspendLayout();
            Text = Textos.NomeDoApp;
            Conteudo.Controls.Add(new Label
            {
                Name = "TextoDaMensagem",
                Text = texto,
                AutoSize = true,
                MaximumSize = new Size(440, 0),
                Margin = new Padding(3, 3, 3, 12)
            });

            for (int indice = 0; indice < opcoes.Length; indice++)
            {
                int escolha = indice;
                Button botao = AdicionarBotao(opcoes[indice], () => Escolher(escolha));
                if (indice == 0)
                {
                    AcceptButton = botao;
                    CancelButton = botao;
                }
            }

            if (permiteCancelar)
            {
                CancelButton = AdicionarBotao(Textos.Cancelar, Close);
            }

            ResumeLayout(true);
        }

        /// <summary>Indice da opcao clicada, ou null se a janela foi cancelada.</summary>
        public int? Escolha { get; private set; }

        private void Escolher(int indice)
        {
            Escolha = indice;
            Close();
        }
    }
}
