using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>
    /// O que o dialogo do bip pede para gravar. Null em um campo significa nao mexer nele, em nenhuma celula do escopo.
    /// </summary>
    public sealed class AlteracaoDeBip
    {
        public AlteracaoDeBip(
            bool? finalLigado = null,
            bool? preFinalLigado = null,
            int? minutosPreFinal = null,
            bool aplicarEmTodosOsDias = false,
            bool aplicarEmTodaAGrade = false)
        {
            if (minutosPreFinal.HasValue)
            {
                ConfiguracaoBip.ValidarMinutosPreFinal(minutosPreFinal.Value);
            }

            FinalLigado = finalLigado;
            PreFinalLigado = preFinalLigado;
            MinutosPreFinal = minutosPreFinal;
            AplicarEmTodosOsDias = aplicarEmTodosOsDias;
            AplicarEmTodaAGrade = aplicarEmTodaAGrade;
        }

        public bool? FinalLigado { get; }

        public bool? PreFinalLigado { get; }

        public int? MinutosPreFinal { get; }

        /// <summary>O horario da celula de origem, de segunda a domingo, inclusive celulas travadas.</summary>
        public bool AplicarEmTodosOsDias { get; }

        /// <summary>Todos os dias e horarios, inclusive celulas travadas. Manda no AplicarEmTodosOsDias.</summary>
        public bool AplicarEmTodaAGrade { get; }

        public bool EstaVazia
        {
            get { return !FinalLigado.HasValue && !PreFinalLigado.HasValue && !MinutosPreFinal.HasValue; }
        }
    }
}
