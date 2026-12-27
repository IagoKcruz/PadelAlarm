using System.Windows.Forms;

namespace PadelAlarm.Desktop.Mensagens
{
    /// <summary>
    /// Substitui o MessageBox, que toca o som de alerta do Windows: ele sairia no amplificador, que fica no maximo.
    /// </summary>
    internal sealed class Mensageiro : IMensageiro
    {
        public void Informar(string texto)
        {
            using (DialogoDeMensagem dialogo = new DialogoDeMensagem(texto, "OK", false))
            {
                Mostrar(dialogo);
            }
        }

        public bool Confirmar(string pergunta, string textoDoBotao)
        {
            using (DialogoDeMensagem dialogo = new DialogoDeMensagem(pergunta, textoDoBotao, true))
            {
                return Mostrar(dialogo) == DialogResult.OK;
            }
        }

        private static DialogResult Mostrar(DialogoDeMensagem dialogo)
        {
            Form dono = Form.ActiveForm;
            if (dono != null)
            {
                return dialogo.ShowDialog(dono);
            }

            // Chamado pela bandeja: sem janela dona, a mensagem poderia abrir atras do Chrome.
            dialogo.StartPosition = FormStartPosition.CenterScreen;
            dialogo.TopMost = true;
            return dialogo.ShowDialog();
        }
    }
}
