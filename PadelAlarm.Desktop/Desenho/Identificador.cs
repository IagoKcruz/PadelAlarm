using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace PadelAlarm.Desktop.Desenho
{
    /// <summary>
    /// Name do controle, que o UI Automation publica como AutomationId. Sem ele o Windows usa o numero da janela, que
    /// muda a cada execucao.
    /// </summary>
    internal static class Identificador
    {
        /// <summary>Ex.: "Adicionar horário" vira "AdicionarHorario".</summary>
        public static string Criar(string texto)
        {
            StringBuilder resultado = new StringBuilder();
            bool inicioDePalavra = true;
            foreach (char letra in texto.Normalize(NormalizationForm.FormD)
                .Where(letra => CharUnicodeInfo.GetUnicodeCategory(letra) != UnicodeCategory.NonSpacingMark))
            {
                if (char.IsLetterOrDigit(letra))
                {
                    resultado.Append(inicioDePalavra ? char.ToUpperInvariant(letra) : letra);
                }

                inicioDePalavra = !char.IsLetterOrDigit(letra);
            }

            return resultado.ToString();
        }

        /// <summary>Da um Name, tirado do AccessibleName, a todos os controles que ainda nao tem.</summary>
        public static void Preencher(Control raiz)
        {
            foreach (Control controle in raiz.Controls)
            {
                if (string.IsNullOrEmpty(controle.Name) && !string.IsNullOrEmpty(controle.AccessibleName))
                {
                    controle.Name = Criar(controle.AccessibleName);
                }

                Preencher(controle);
            }
        }
    }
}
