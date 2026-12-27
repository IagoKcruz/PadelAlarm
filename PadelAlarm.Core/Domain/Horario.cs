using System;

namespace PadelAlarm.Core.Domain
{
    /// <summary>Linha da grade (nivel 2). Imutavel; null nas sobrescritas significa herdar o padrao global.</summary>
    public sealed class Horario
    {
        private static readonly TimeSpan UmDia = TimeSpan.FromDays(1);

        public Horario(
            int id,
            TimeSpan inicio,
            TimeSpan fim,
            bool? preFinalLigado = null,
            int? minutosPreFinal = null)
        {
            if (inicio < TimeSpan.Zero || inicio >= UmDia)
            {
                throw new ArgumentOutOfRangeException(nameof(inicio), "O inicio deve estar entre 00:00 e 23:59.");
            }

            if (fim < TimeSpan.Zero || fim >= UmDia)
            {
                throw new ArgumentOutOfRangeException(nameof(fim), "O fim deve estar entre 00:00 e 23:59.");
            }

            if (inicio == fim)
            {
                throw new ArgumentException("O inicio e o fim do horario nao podem ser iguais.", nameof(fim));
            }

            if (minutosPreFinal.HasValue)
            {
                ConfiguracaoBip.ValidarMinutosPreFinal(minutosPreFinal.Value);
            }

            Id = id;
            Inicio = inicio;
            Fim = fim;
            PreFinalLigado = preFinalLigado;
            MinutosPreFinal = minutosPreFinal;
        }

        public int Id { get; }

        public TimeSpan Inicio { get; }

        /// <summary>Menor que o Inicio quando o horario termina no dia seguinte (ex.: 23:30-00:45).</summary>
        public TimeSpan Fim { get; }

        public bool? PreFinalLigado { get; }

        public int? MinutosPreFinal { get; }

        public bool AtravessaMeiaNoite
        {
            get { return Fim < Inicio; }
        }

        public TimeSpan Duracao
        {
            get { return AtravessaMeiaNoite ? Fim + UmDia - Inicio : Fim - Inicio; }
        }

        public bool Sobrepoe(Horario outro)
        {
            // A grade se repete todos os dias, entao a comparacao e circular: 23:30-00:45 conflita com 00:00-01:15.
            return DistanciaCircular(Inicio, outro.Inicio) < Duracao
                || DistanciaCircular(outro.Inicio, Inicio) < outro.Duracao;
        }

        public Horario ComPeriodo(TimeSpan inicio, TimeSpan fim)
        {
            return new Horario(Id, inicio, fim, PreFinalLigado, MinutosPreFinal);
        }

        public Horario ComPreFinal(bool? preFinalLigado, int? minutosPreFinal)
        {
            return new Horario(Id, Inicio, Fim, preFinalLigado, minutosPreFinal);
        }

        public override string ToString()
        {
            return Inicio.ToString(@"hh\:mm") + "-" + Fim.ToString(@"hh\:mm");
        }

        private static TimeSpan DistanciaCircular(TimeSpan origem, TimeSpan destino)
        {
            TimeSpan distancia = destino - origem;
            return distancia < TimeSpan.Zero ? distancia + UmDia : distancia;
        }
    }
}
