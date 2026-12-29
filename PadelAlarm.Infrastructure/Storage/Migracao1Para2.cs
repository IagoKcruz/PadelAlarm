using System.Linq;
using Newtonsoft.Json.Linq;

namespace PadelAlarm.Infrastructure.Storage
{
    /// <summary>
    /// A versao 2 trouxe o bip final por horario e o horario proprio de cada dia. Nenhum dos dois existia, entao todo
    /// horario herda o padrao global e todo dia segue o molde.
    /// </summary>
    internal sealed class Migracao1Para2 : IMigracao
    {
        public int De
        {
            get { return 1; }
        }

        public int Para
        {
            get { return 2; }
        }

        public void Aplicar(JObject documento)
        {
            // Secao ausente ou malformada passa direto: quem recusa, com a mensagem certa, e a leitura do documento.
            JArray horarios = documento["horarios"] as JArray ?? new JArray();
            foreach (JObject horario in horarios.OfType<JObject>())
            {
                horario["finalLigado"] = null;
            }
        }
    }
}
