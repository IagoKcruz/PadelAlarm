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
            using (DialogoDeMensagem dialogo = new DialogoDeMensagem(texto, false, Textos.Ok))
            {
                Mostrar(dialogo);
            }
        }

        public bool Confirmar(string pergunta, string textoDoBotao)
        {
            return Escolher(pergunta, textoDoBotao).HasValue;
        }

        public int? Escolher(string pergunta, params string[] opcoes)
        {
            using (DialogoDeMensagem dialogo = new DialogoDeMensagem(pergunta, true, opcoes))
            {
                Mostrar(dialogo);
                return dialogo.Escolha;
            }
        }

        private static void Mostrar(DialogoDeMensagem dialogo)
        {
            Form dono = Form.ActiveForm;
            if (dono != null)
            {
                dialogo.ShowDialog(dono);
                return;
            }

            // Chamado pela bandeja: sem janela dona, a mensagem poderia abrir atras do Chrome.
            dialogo.StartPosition = FormStartPosition.CenterScreen;
            dialogo.TopMost = true;
            dialogo.ShowDialog();
        }
    }
}
