using System.Globalization;

namespace PadelAlarm.Core.Application
{
    /// <summary>Preenche os {0}, {1}... de um texto vindo dos arquivos .resx.</summary>
    public static class Modelo
    {
        public static string Preencher(string modelo, params object[] valores)
        {
            return string.Format(CultureInfo.CurrentCulture, modelo, valores);
        }
    }
}
