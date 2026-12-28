using System;

namespace PadelAlarm.Core.Domain
{
    /// <summary>Um horario efetivo em um dia, posicionado na semana.</summary>
    internal sealed class OcorrenciaDeHorario
    {
        private static readonly TimeSpan UmaSemana = TimeSpan.FromDays(7);

        private readonly TimeSpan _inicioNaSemana;

        public OcorrenciaDeHorario(Horario horario, DiaDaSemana dia)
        {
            Horario = horario;
            Dia = dia;
            _inicioNaSemana = TimeSpan.FromDays((int)dia - (int)DiaDaSemana.Segunda) + horario.Inicio;
        }

        public Horario Horario { get; }

        public DiaDaSemana Dia { get; }

        public bool Sobrepoe(OcorrenciaDeHorario outra)
        {
            // Circular na semana: o que passa da meia-noite de domingo cai na segunda.
            return DistanciaCircular(_inicioNaSemana, outra._inicioNaSemana) < Horario.Duracao
                || DistanciaCircular(outra._inicioNaSemana, _inicioNaSemana) < outra.Horario.Duracao;
        }

        private static TimeSpan DistanciaCircular(TimeSpan origem, TimeSpan destino)
        {
            TimeSpan distancia = destino - origem;
            return distancia < TimeSpan.Zero ? distancia + UmaSemana : distancia;
        }
    }
}
