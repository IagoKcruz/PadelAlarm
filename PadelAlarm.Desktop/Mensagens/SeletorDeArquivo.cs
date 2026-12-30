using System.Windows.Forms;

namespace PadelAlarm.Desktop.Mensagens
{
    internal sealed class SeletorDeArquivo : ISeletorDeArquivo
    {
        public string EscolherSom()
        {
            using (OpenFileDialog dialogo = new OpenFileDialog
            {
                Title = Textos.AdicionarSom,
                Filter = Textos.FiltroDeSons,
                CheckFileExists = true,

                // Sem isto a pasta atual do programa passaria a ser o pendrive, que nao poderia ser ejetado.
                RestoreDirectory = true
            })
            {
                return dialogo.ShowDialog(Form.ActiveForm) == DialogResult.OK ? dialogo.FileName : null;
            }
        }
    }
}
