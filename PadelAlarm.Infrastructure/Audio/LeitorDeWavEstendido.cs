using NAudio.Wave;

namespace PadelAlarm.Infrastructure.Audio
{
    /// <summary>
    /// Le PCM com cabecalho estendido sem passar pelo Media Foundation, que nao existe no Windows 7 N e KN.
    /// </summary>
    internal sealed class LeitorDeWavEstendido : RawSourceWaveStream
    {
        private readonly WaveFileReader _leitor;

        public LeitorDeWavEstendido(WaveFileReader leitor)
            : base(leitor, CriarFormatoSimples(leitor.WaveFormat))
        {
            _leitor = leitor;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                // A classe base nao fecha a origem, e o arquivo ficaria preso.
                _leitor.Dispose();
            }

            base.Dispose(disposing);
        }

        private static WaveFormat CriarFormatoSimples(WaveFormat formato)
        {
            return new WaveFormat(formato.SampleRate, formato.BitsPerSample, formato.Channels);
        }
    }
}
