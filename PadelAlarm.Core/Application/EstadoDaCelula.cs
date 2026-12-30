using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    public sealed class EstadoDaCelula
    {
        public EstadoDaCelula(
            Horario horario,
            ConfiguracaoBip configuracao,
            bool cadeadoFechado,
            bool possuiAlteracao,
            ExcecaoDeHorario excecao)
        {
            Horario = horario;
            Configuracao = configuracao;
            CadeadoFechado = cadeadoFechado;
            PossuiAlteracao = possuiAlteracao;
            Excecao = excecao;
        }

        /// <summary>Horario efetivo naquele dia; Inicio, Fim e PeriodoDoDia podem ser diferentes dos do molde.</summary>
        public Horario Horario { get; }

        /// <summary>Resultado da cascata.</summary>
        public ConfiguracaoBip Configuracao { get; }

        public bool CadeadoFechado { get; }

        /// <summary>Bip ligado ou desligado so nesta celula. Nao inclui periodo nem minutos proprios.</summary>
        public bool PossuiAlteracao { get; }

        /// <summary>
        /// Periodo e minutos deste dia diferentes dos do molde, ou null. Na celula travada pode ser so o que o cadeado
        /// guardou.
        /// </summary>
        public ExcecaoDeHorario Excecao { get; }

        /// <summary>Com o cadeado aberto, verdadeiro quando "voltar ao molde" tem o que desfazer.</summary>
        public bool DifereDoMolde
        {
            get { return Excecao != null; }
        }
    }
}
