using System;

namespace PadelAlarm.Core.Application
{
    /// <summary>
    /// Ate quando os bips ja foram conferidos, guardado entre uma execucao e outra. Nenhum metodo pode lancar
    /// excecao: perder o marcador nao pode calar os bips.
    /// </summary>
    public interface IMarcadorDeVerificacao
    {
        /// <summary>Null se nunca foi gravado ou se nao der para ler.</summary>
        DateTime? Ler();

        void Gravar(DateTime verificadoAte);
    }
}
