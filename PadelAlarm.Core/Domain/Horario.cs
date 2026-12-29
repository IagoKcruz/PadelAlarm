using System;
using System.Globalization;

namespace PadelAlarm.Core.Domain
{
    /// <summary>Linha da grade (nivel 2). Imutavel; null nas sobrescritas significa herdar o padrao global.</summary>
    public sealed class Horario
    {
        private static readonly TimeSpan UmDia = TimeSpan.FromDays(1);
        private static readonly TimeSpan InicioDaTarde = TimeSpan.FromHours(12);
        private static readonly TimeSpan InicioDaNoite = TimeSpan.FromHours(18);

        public Horario(
            int id,
            TimeSpan inicio,
            TimeSpan fim,
            bool? preFinalLigado = null,
            int? minutosPreFinal = null,
            bool? finalLigado = null)
        {
            ValidarPeriodo(inicio, fim);
            if (minutosPreFinal.HasValue)
            {
                ConfiguracaoBip.ValidarMinutosPreFinal(minutosPreFinal.Value);
            }

            Id = id;
            Inicio = inicio;
            Fim = fim;
            PreFinalLigado = preFinalLigado;
            MinutosPreFinal = minutosPreFinal;
            FinalLigado = finalLigado;
        }

        public int Id { get; }

        public TimeSpan Inicio { get; }

        /// <summary>Menor que o Inicio quando o horario termina no dia seguinte (ex.: 23:30-00:45).</summary>
        public TimeSpan Fim { get; }

        public bool? PreFinalLigado { get; }

        public int? MinutosPreFinal { get; }

        public bool? FinalLigado { get; }

        /// <summary>Conta so pelo inicio: 11:00-12:15 e manha, 12:00 em ponto e tarde e 18:00 em ponto e noite.</summary>
        public PeriodoDoDia PeriodoDoDia
        {
            get
            {
                if (Inicio < InicioDaTarde)
                {
                    return PeriodoDoDia.Manha;
                }

                return Inicio < InicioDaNoite ? PeriodoDoDia.Tarde : PeriodoDoDia.Noite;
            }
        }

        public bool AtravessaMeiaNoite
        {
            get { return Fim < Inicio; }
        }

        public TimeSpan Duracao
        {
            get { return AtravessaMeiaNoite ? Fim + UmDia - Inicio : Fim - Inicio; }
        }

        public static void ValidarPeriodo(TimeSpan inicio, TimeSpan fim)
        {
            if (inicio < TimeSpan.Zero || inicio >= UmDia)
            {
                throw new ArgumentOutOfRangeException(nameof(inicio), "O início deve estar entre 00:00 e 23:59.");
            }

            if (fim < TimeSpan.Zero || fim >= UmDia)
            {
                throw new ArgumentOutOfRangeException(nameof(fim), "O fim deve estar entre 00:00 e 23:59.");
            }

            if (inicio == fim)
            {
                throw new ArgumentException("O início e o fim do horário não podem ser iguais.", nameof(fim));
            }
        }

        public bool Sobrepoe(Horario outro)
        {
            // O molde se repete todos os dias, entao a comparacao e circular: 23:30-00:45 conflita com 00:00-01:15.
            return DistanciaCircular(Inicio, outro.Inicio) < Duracao
                || DistanciaCircular(outro.Inicio, Inicio) < outro.Duracao;
        }

        public Horario ComPeriodo(TimeSpan inicio, TimeSpan fim)
        {
            return new Horario(Id, inicio, fim, PreFinalLigado, MinutosPreFinal, FinalLigado);
        }

        public Horario ComBips(bool? finalLigado, bool? preFinalLigado, int? minutosPreFinal)
        {
            return new Horario(Id, Inicio, Fim, preFinalLigado, minutosPreFinal, finalLigado);
        }

        public override string ToString()
        {
            return Inicio.ToString(@"hh\:mm", CultureInfo.InvariantCulture)
                + "-" + Fim.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
        }

        private static TimeSpan DistanciaCircular(TimeSpan origem, TimeSpan destino)
        {
            TimeSpan distancia = destino - origem;
            return distancia < TimeSpan.Zero ? distancia + UmDia : distancia;
        }
    }
}
