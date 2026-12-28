using System;
using System.Runtime.InteropServices;
using NAudio.MediaFoundation;

namespace PadelAlarm.Infrastructure.Audio
{
    internal static class SuporteAMp3
    {
        private const int NaoImplementado = unchecked((int)0x80004001);

        /// <summary>Windows 7 N e KN nao trazem o Media Foundation, ou o trazem sem o decodificador.</summary>
        public static bool Falta(Exception excecao)
        {
            COMException falhaCom = excecao as COMException;
            return excecao is DllNotFoundException
                || excecao is NotImplementedException
                || (falhaCom != null
                    && (falhaCom.ErrorCode == NaoImplementado
                        || falhaCom.ErrorCode == MediaFoundationErrors.MF_E_TOPO_CODEC_NOT_FOUND));
        }
    }
}
