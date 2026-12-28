using System;
using NAudio.Dmo;
using NAudio.Wave;

namespace PadelAlarm.Infrastructure.Audio
{
    internal static class FormatoDeWav
    {
        private const int PosicaoDoSubformato = 6;
        private const int TamanhoDoGuid = 16;

        /// <summary>
        /// Alguns editores gravam PCM comum com o cabecalho estendido; nesse caso o tipo de verdade fica no subformato.
        /// </summary>
        public static bool EhPcm(WaveFormat formato)
        {
            if (formato.Encoding != WaveFormatEncoding.Extensible)
            {
                return formato.Encoding == WaveFormatEncoding.Pcm;
            }

            WaveFormatExtraData estendido = formato as WaveFormatExtraData;
            if (estendido == null || estendido.ExtraSize < PosicaoDoSubformato + TamanhoDoGuid)
            {
                return false;
            }

            byte[] subformato = new byte[TamanhoDoGuid];
            Array.Copy(estendido.ExtraData, PosicaoDoSubformato, subformato, 0, TamanhoDoGuid);
            return new Guid(subformato) == AudioMediaSubtypes.MEDIASUBTYPE_PCM;
        }
    }
}
