using System;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Infrastructure.Audio
{
    /// <summary>Interna ao cadastro de sons: vira ResultadoDoCadastroDeSom antes de chegar a tela.</summary>
    internal sealed class SomRecusadoException : Exception
    {
        public SomRecusadoException(MotivoDaRecusaDeSom motivo, string mensagem)
            : base(mensagem)
        {
            Motivo = motivo;
        }

        public MotivoDaRecusaDeSom Motivo { get; }
    }
}
