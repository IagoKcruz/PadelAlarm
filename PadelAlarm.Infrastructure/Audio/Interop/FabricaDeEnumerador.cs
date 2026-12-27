using System;
using System.Runtime.InteropServices;

namespace PadelAlarm.Infrastructure.Audio.Interop
{
    internal static class FabricaDeEnumerador
    {
        private const int ServidorNoProcesso = 1;

        private static readonly Guid ClasseDoEnumerador = new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E");

        /// <summary>
        /// O Windows devolve sempre o mesmo objeto por processo, e o NAudio tambem o usa. Um wrapper unico evita
        /// que um lado solte o objeto que o outro ainda esta usando.
        /// </summary>
        public static IMMDeviceEnumerator Criar()
        {
            Guid classe = ClasseDoEnumerador;
            Guid interfaceId = typeof(IMMDeviceEnumerator).GUID;
            Marshal.ThrowExceptionForHR(
                CoCreateInstance(ref classe, IntPtr.Zero, ServidorNoProcesso, ref interfaceId, out IntPtr ponteiro));
            try
            {
                return (IMMDeviceEnumerator)Marshal.GetUniqueObjectForIUnknown(ponteiro);
            }
            finally
            {
                Marshal.Release(ponteiro);
            }
        }

        [DllImport("ole32.dll")]
        private static extern int CoCreateInstance(
            ref Guid classe,
            IntPtr agregador,
            int contexto,
            ref Guid interfaceId,
            out IntPtr instancia);
    }
}
