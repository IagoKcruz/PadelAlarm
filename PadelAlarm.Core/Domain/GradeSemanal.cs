using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Core.Domain
{
    /// <summary>
    /// Molde da semana, suas celulas e o que cada dia tem de diferente do molde. Imutavel: cada alteracao devolve uma
    /// grade nova.
    /// Um horario sem celula em um dia ainda nao foi replicado para aquele dia e nao toca.
    /// </summary>
    public sealed class GradeSemanal
    {
        private readonly Dictionary<Tuple<int, DiaDaSemana>, CelulaGrade> _celulas;
        private readonly Dictionary<Tuple<int, DiaDaSemana>, ExcecaoDeHorario> _excecoes;

        public GradeSemanal()
            : this(Enumerable.Empty<Horario>(), Enumerable.Empty<CelulaGrade>())
        {
        }

        public GradeSemanal(IEnumerable<Horario> horarios, IEnumerable<CelulaGrade> celulas)
            : this(horarios, celulas, Enumerable.Empty<ExcecaoDeHorario>())
        {
        }

        public GradeSemanal(
            IEnumerable<Horario> horarios,
            IEnumerable<CelulaGrade> celulas,
            IEnumerable<ExcecaoDeHorario> excecoes)
        {
            List<Horario> ordenados = horarios.OrderBy(horario => horario.Inicio).ToList();
            ValidarIds(ordenados);
            Horarios = ordenados.AsReadOnly();

            Dictionary<int, int> ordemPorId = ordenados
                .Select((horario, indice) => new { horario.Id, indice })
                .ToDictionary(item => item.Id, item => item.indice);

            _celulas = new Dictionary<Tuple<int, DiaDaSemana>, CelulaGrade>();
            foreach (CelulaGrade celula in celulas)
            {
                if (!ordemPorId.ContainsKey(celula.HorarioId))
                {
                    throw new ArgumentException(
                        Modelo.Preencher(Mensagens.CelulaDeHorarioInexistente, celula.HorarioId),
                        nameof(celulas));
                }

                _celulas.Add(Tuple.Create(celula.HorarioId, celula.Dia), celula);
            }

            Celulas = _celulas.Values
                .OrderBy(celula => ordemPorId[celula.HorarioId])
                .ThenBy(celula => celula.Dia)
                .ToList()
                .AsReadOnly();

            _excecoes = new Dictionary<Tuple<int, DiaDaSemana>, ExcecaoDeHorario>();
            foreach (ExcecaoDeHorario excecao in excecoes)
            {
                Tuple<int, DiaDaSemana> chave = Tuple.Create(excecao.HorarioId, excecao.Dia);
                if (!_celulas.ContainsKey(chave))
                {
                    throw new ArgumentException(
                        Modelo.Preencher(Mensagens.HorarioDoDiaForaDoDia, excecao.Dia, excecao.HorarioId),
                        nameof(excecoes));
                }

                _excecoes.Add(chave, excecao);
            }

            Excecoes = _excecoes.Values
                .OrderBy(excecao => ordemPorId[excecao.HorarioId])
                .ThenBy(excecao => excecao.Dia)
                .ToList()
                .AsReadOnly();

            ConflitoDeHorario conflito = SobreposicaoDaGrade.Procurar(Horarios, Celulas, Excecoes);
            if (conflito != null)
            {
                throw new HorarioSobrepostoException(conflito);
            }
        }

        /// <summary>O molde da semana, ordenado pelo inicio.</summary>
        public IReadOnlyList<Horario> Horarios { get; }

        /// <summary>Ordenadas por horario e dia.</summary>
        public IReadOnlyList<CelulaGrade> Celulas { get; }

        /// <summary>So os dias que diferem do molde, ordenados por horario e dia.</summary>
        public IReadOnlyList<ExcecaoDeHorario> Excecoes { get; }

        /// <summary>O horario como esta no molde. Para o que vale em um dia, use ObterHorarioDoDia.</summary>
        public Horario ObterHorario(int horarioId)
        {
            return Horarios.FirstOrDefault(horario => horario.Id == horarioId)
                ?? throw new KeyNotFoundException(Modelo.Preencher(Mensagens.HorarioNaoEncontrado, horarioId));
        }

        /// <summary>Devolve null quando o horario nao foi replicado para o dia.</summary>
        public CelulaGrade ObterCelula(int horarioId, DiaDaSemana dia)
        {
            CelulaGrade celula;
            _celulas.TryGetValue(Tuple.Create(horarioId, dia), out celula);
            return celula;
        }

        /// <summary>
        /// Devolve null quando o dia nao tem nada proprio. Com o cadeado fechado, o que vale e o que ele guardou.
        /// </summary>
        public ExcecaoDeHorario ObterExcecao(int horarioId, DiaDaSemana dia)
        {
            ExcecaoDeHorario excecao;
            _excecoes.TryGetValue(Tuple.Create(horarioId, dia), out excecao);
            return excecao;
        }

        /// <summary>O horario com o periodo e os minutos que valem naquele dia.</summary>
        public Horario ObterHorarioDoDia(int horarioId, DiaDaSemana dia)
        {
            Horario molde = ObterHorario(horarioId);
            return ObterCelula(horarioId, dia)?.Guardado?.AplicarAo(molde)
                ?? ObterExcecao(horarioId, dia)?.AplicarAo(molde)
                ?? molde;
        }

        public GradeSemanal ComCelulas(IEnumerable<CelulaGrade> celulas)
        {
            return new GradeSemanal(Horarios, celulas, Excecoes);
        }

        /// <param name="atual">A propria instancia que esta na grade.</param>
        internal GradeSemanal TrocarCelula(CelulaGrade atual, CelulaGrade nova)
        {
            return ComCelulas(Celulas.Select(celula => ReferenceEquals(celula, atual) ? nova : celula));
        }

        private static void ValidarIds(IReadOnlyList<Horario> horarios)
        {
            IGrouping<int, Horario> repetido = horarios
                .GroupBy(horario => horario.Id)
                .FirstOrDefault(grupo => grupo.Count() > 1);
            if (repetido != null)
            {
                throw new ArgumentException(Modelo.Preencher(Mensagens.IdDeHorarioRepetido, repetido.Key), nameof(horarios));
            }
        }
    }
}
