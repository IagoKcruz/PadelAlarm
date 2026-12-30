using System;
using System.Collections.Generic;
using System.Drawing;

namespace PadelAlarm.Desktop.Desenho
{
    /// <summary>
    /// Guarda os pinceis e canetas de um controle entre uma pintura e outra. Um por controle, nunca estatico: o GDI+ nao
    /// aceita o mesmo objeto em duas threads. Quem pede nao descarta.
    /// </summary>
    internal sealed class PinceisECanetas : IDisposable
    {
        private readonly Dictionary<Color, SolidBrush> _pinceis = new Dictionary<Color, SolidBrush>();
        private readonly Dictionary<(Color Cor, float Espessura), Pen> _canetas =
            new Dictionary<(Color Cor, float Espessura), Pen>();

        public SolidBrush ObterPincel(Color cor)
        {
            if (!_pinceis.TryGetValue(cor, out SolidBrush pincel))
            {
                pincel = new SolidBrush(cor);
                _pinceis.Add(cor, pincel);
            }

            return pincel;
        }

        public Pen ObterCaneta(Color cor, float espessura = 1)
        {
            if (!_canetas.TryGetValue((cor, espessura), out Pen caneta))
            {
                caneta = new Pen(cor, espessura);
                _canetas.Add((cor, espessura), caneta);
            }

            return caneta;
        }

        /// <summary>Descarta o que estava guardado. Ainda pode ser usado depois: comeca vazio.</summary>
        public void Limpar()
        {
            foreach (SolidBrush pincel in _pinceis.Values)
            {
                pincel.Dispose();
            }

            foreach (Pen caneta in _canetas.Values)
            {
                caneta.Dispose();
            }

            _pinceis.Clear();
            _canetas.Clear();
        }

        public void Dispose()
        {
            Limpar();
        }
    }
}
