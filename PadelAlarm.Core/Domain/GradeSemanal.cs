using System;
using System.Collections.Generic;
using System.Linq;

namespace PadelAlarm.Core.Domain
{
    /// <summary>
    /// Grade base e suas celulas. Imutavel: cada alteracao devolve uma grade nova.
    /// Um horario sem celula em um dia ainda nao foi replicado para aquele dia e nao toca.
    /// </summary>
    public sealed class GradeSemanal
    {
        private readonly Dictionary<Tuple<int, DiaDaSemana>, CelulaGrade> _celulas;

        public GradeSemanal()
            : this(Enumerable.Empty<Horario>(), Enumerable.Empty<CelulaGrade>())
        {
        }

        public GradeSemanal(IEnumerable<Horario> horarios, IEnumerable<CelulaGrade> celulas)
        {
            List<Horario> ordenados = horarios.OrderBy(horario => horario.Inicio).ToList();
            ValidarHorarios(ordenados);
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
                        "Existe celula para o horario inexistente " + celula.HorarioId + ".",
                        nameof(celulas));
                }

                _celulas.Add(Tuple.Create(celula.HorarioId, celula.Dia), celula);
            }

            Celulas = _celulas.Values
                .OrderBy(celula => ordemPorId[celula.HorarioId])
                .ThenBy(celula => celula.Dia)
                .ToList()
                .AsReadOnly();
        }

        /// <summary>Ordenados pelo inicio.</summary>
        public IReadOnlyList<Horario> Horarios { get; }

        /// <summary>Ordenadas por horario e dia.</summary>
        public IReadOnlyList<CelulaGrade> Celulas { get; }

        public Horario ObterHorario(int horarioId)
        {
            return Horarios.FirstOrDefault(horario => horario.Id == horarioId)
                ?? throw new KeyNotFoundException("Horario " + horarioId + " nao encontrado.");
        }

        /// <summary>Devolve null quando o horario nao foi replicado para o dia.</summary>
        public CelulaGrade ObterCelula(int horarioId, DiaDaSemana dia)
        {
            CelulaGrade celula;
            _celulas.TryGetValue(Tuple.Create(horarioId, dia), out celula);
            return celula;
        }

        private static void ValidarHorarios(IReadOnlyList<Horario> horarios)
        {
            for (int indice = 0; indice < horarios.Count; indice++)
            {
                for (int seguinte = indice + 1; seguinte < horarios.Count; seguinte++)
                {
                    if (horarios[indice].Id == horarios[seguinte].Id)
                    {
                        throw new ArgumentException("Id de horario repetido: " + horarios[indice].Id + ".", nameof(horarios));
                    }

                    if (horarios[indice].Sobrepoe(horarios[seguinte]))
                    {
                        throw new HorarioSobrepostoException(horarios[seguinte], horarios[indice]);
                    }
                }
            }
        }
    }
}
