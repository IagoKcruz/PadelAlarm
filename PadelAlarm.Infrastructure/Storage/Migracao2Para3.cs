using Newtonsoft.Json.Linq;

namespace PadelAlarm.Infrastructure.Storage
{
    /// <summary>
    /// A versao 3 so troca o nome de "versao", que se confundia com a versao do programa, para "versaoDoEsquema".
    /// </summary>
    internal sealed class Migracao2Para3 : IMigracao
    {
        public int De
        {
            get { return 2; }
        }

        public int Para
        {
            get { return 3; }
        }

        public void Aplicar(JObject documento)
        {
            documento[MigradorDeConfiguracao.CampoDaVersao] = documento[MigradorDeConfiguracao.CampoAntigoDaVersao];
            documento.Remove(MigradorDeConfiguracao.CampoAntigoDaVersao);
        }
    }
}
