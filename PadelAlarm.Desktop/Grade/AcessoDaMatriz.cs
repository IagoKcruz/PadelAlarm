using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>A matriz para o leitor de tela e o UI Automation: um filho para cada parte desenhada.</summary>
    internal sealed class AcessoDaMatriz : Control.ControlAccessibleObject
    {
        private readonly MatrizDaGrade _matriz;
        private IReadOnlyList<AlvoDaMatriz> _alvos;
        private AcessoDoAlvo[] _filhos = Array.Empty<AcessoDoAlvo>();

        public AcessoDaMatriz(MatrizDaGrade matriz)
            : base(matriz)
        {
            _matriz = matriz;
        }

        public override AccessibleRole Role
        {
            get { return AccessibleRole.Grouping; }
        }

        /// <summary>Os mesmos objetos enquanto a grade tiver as mesmas partes.</summary>
        internal AcessoDoAlvo[] Filhos
        {
            get
            {
                if (!ReferenceEquals(_alvos, _matriz.Alvos))
                {
                    _alvos = _matriz.Alvos;
                    _filhos = _alvos.Select(alvo => new AcessoDoAlvo(_matriz, this, alvo)).ToArray();
                }

                return _filhos;
            }
        }

        public override int GetChildCount()
        {
            return Filhos.Length;
        }

        public override AccessibleObject GetChild(int index)
        {
            return index >= 0 && index < Filhos.Length ? Filhos[index] : null;
        }

        public override AccessibleObject HitTest(int x, int y)
        {
            Point ponto = _matriz.PointToClient(new Point(x, y));
            AlvoDaMatriz alvo = _matriz.LocalizarAlvo(ponto);
            if (alvo != null)
            {
                return Filhos.First(filho => filho.EhDo(alvo));
            }

            return _matriz.ClientRectangle.Contains(ponto) ? this : null;
        }
    }
}
