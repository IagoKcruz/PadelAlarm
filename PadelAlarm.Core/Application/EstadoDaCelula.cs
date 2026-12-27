using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    public sealed class EstadoDaCelula
    {
        public EstadoDaCelula(ConfiguracaoBip configuracao, bool cadeadoFechado, bool possuiAlteracao)
        {
            Configuracao = configuracao;
            CadeadoFechado = cadeadoFechado;
            PossuiAlteracao = possuiAlteracao;
        }

        /// <summary>Resultado da cascata.</summary>
        public ConfiguracaoBip Configuracao { get; }

        public bool CadeadoFechado { get; }

        public bool PossuiAlteracao { get; }
    }
}
