using System;

namespace PadelAlarm.Infrastructure.Audio
{
    internal interface ISessaoDeAudio : IDisposable
    {
        /// <summary>Volume da sessao, de 0 a 1.</summary>
        float Volume { get; set; }
    }
}
