using System;
using System.Drawing;

namespace PadelAlarm.Desktop.Grade
{
    internal sealed class AlvoAcionadoEventArgs : EventArgs
    {
        public AlvoAcionadoEventArgs(AlvoDaMatriz alvo, Point posicao)
        {
            Alvo = alvo;
            Posicao = posicao;
        }

        public AlvoDaMatriz Alvo { get; }

        public Point Posicao { get; }
    }
}
