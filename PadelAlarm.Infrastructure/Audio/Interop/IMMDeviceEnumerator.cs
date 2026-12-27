using System;
using System.Runtime.InteropServices;

namespace PadelAlarm.Infrastructure.Audio.Interop
{
    /// <summary>
    /// A ordem dos metodos nas interfaces desta pasta e a da vtable do Windows. So estao declarados os metodos
    /// ate o ultimo que o app usa.
    /// </summary>
    [ComImport]
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceEnumerator
    {
        [PreserveSig]
        int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);

        [PreserveSig]
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);

        [PreserveSig]
        int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
    }
}
