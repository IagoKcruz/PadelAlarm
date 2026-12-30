namespace PadelAlarm.Core.Application
{
    /// <summary>Ate onde vai "configurar para os dias da semana" com os horarios marcados, para perguntar antes.</summary>
    public sealed class AlcanceDaReplicacao
    {
        public AlcanceDaReplicacao(int horarios, int dias, bool apagaAjustes, ResultadoDoLote celulas)
        {
            Horarios = horarios;
            Dias = dias;
            ApagaAjustes = apagaAjustes;
            Celulas = celulas;
        }

        /// <summary>Marcados com pelo menos um dia sem cadeado fechado.</summary>
        public int Horarios { get; }

        /// <summary>Dias da semana em que pelo menos um dos marcados vai ficar igual ao molde.</summary>
        public int Dias { get; }

        /// <summary>Algum desses dias tem inicio, fim, minutos ou bips proprios, que vao se perder.</summary>
        public bool ApagaAjustes { get; }

        /// <summary>Dia que ainda nao tem celula conta como alcancado.</summary>
        public ResultadoDoLote Celulas { get; }
    }
}
