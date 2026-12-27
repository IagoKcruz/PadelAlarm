using System;
using System.Runtime.InteropServices;

namespace PadelAlarm.Infrastructure.Audio.Interop
{
    [ComImport]
    [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioSessionManager2
    {
        [PreserveSig]
        int GetAudioSessionControl(ref Guid sessionId, int streamFlags, out IntPtr sessionControl);

        [PreserveSig]
        int GetSimpleAudioVolume(ref Guid sessionId, int streamFlags, out ISimpleAudioVolume volume);

        [PreserveSig]
        int GetSessionEnumerator(out IAudioSessionEnumerator sessions);
    }
}
