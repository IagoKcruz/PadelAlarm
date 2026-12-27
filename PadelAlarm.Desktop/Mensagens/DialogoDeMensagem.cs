using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Desktop.Telas;

namespace PadelAlarm.Desktop.Mensagens
{
    internal sealed class DialogoDeMensagem : DialogoBase
    {
        public DialogoDeMensagem(string texto, string textoDoBotao, bool permiteCancelar)
        {
            SuspendLayout();
            Text = "PadelAlarm";
            Conteudo.Controls.Add(new Label
            {
                Text = texto,
                AutoSize = true,
                MaximumSize = new Size(440, 0),
                Margin = new Padding(3, 3, 3, 12)
            });

            Button confirmar = AdicionarBotao(textoDoBotao);
            confirmar.DialogResult = DialogResult.OK;
            AcceptButton = confirmar;
            CancelButton = confirmar;

            if (permiteCancelar)
            {
                Button cancelar = AdicionarBotao("Cancelar");
                cancelar.DialogResult = DialogResult.Cancel;
                CancelButton = cancelar;
            }

            ResumeLayout(true);
        }
    }
}
