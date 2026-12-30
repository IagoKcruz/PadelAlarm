using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Decide quais campos do dialogo do bip sao aplicados.</summary>
    internal static class MontadorDeAlteracaoDeBip
    {
        /// <summary>
        /// Unico lugar desta decisao, confirmada pelo Iago em 28/12/2026. So vai o que ele mudou: com escopo, mandar os tres
        /// campos religaria bips desligados em outras celulas so porque ele mexeu nos minutos. Com escopo e nada mudado, a
        /// unica leitura possivel e "copie esta celula", e ai vao os tres.
        /// </summary>
        public static AlteracaoDeBip Criar(
            ConfiguracaoBip original,
            bool finalLigado,
            bool preFinalLigado,
            int minutosPreFinal,
            bool aplicarEmTodosOsDias,
            bool aplicarEmTodaAGrade)
        {
            bool mudouFinal = finalLigado != original.FinalLigado;
            bool mudouPreFinal = preFinalLigado != original.PreFinalLigado;
            bool mudouMinutos = minutosPreFinal != original.MinutosPreFinal;
            bool copiarTudo = (aplicarEmTodosOsDias || aplicarEmTodaAGrade)
                && !mudouFinal && !mudouPreFinal && !mudouMinutos;

            return new AlteracaoDeBip(
                mudouFinal || copiarTudo ? finalLigado : (bool?)null,
                mudouPreFinal || copiarTudo ? preFinalLigado : (bool?)null,
                mudouMinutos || copiarTudo ? minutosPreFinal : (int?)null,
                aplicarEmTodosOsDias,
                aplicarEmTodaAGrade);
        }
    }
}
