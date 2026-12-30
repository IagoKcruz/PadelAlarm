using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace PadelAlarm.Medidor
{
    /// <summary>
    /// Conta Invalidate (evento Invalidated) e WM_PAINT de todos os controles da janela, e o tempo pintando a matriz.
    /// Um por janela, e nunca e solto: a dica do mouse se pendura por cima dele, e soltar fora de ordem deixa a matriz surda.
    /// </summary>
    internal sealed class Contador
    {
        private readonly Control _matriz;
        private readonly List<Escuta> _escutas = new List<Escuta>();
        private readonly HashSet<Control> _escutados = new HashSet<Control>();

        public Contador(Control raiz, Control matriz)
        {
            _matriz = matriz;
            Incluir(raiz);
        }

        /// <summary>A matriz vai pintar agora; a regiao a pintar ainda esta marcada na janela.</summary>
        public event EventHandler MatrizVaiPintar;

        /// <summary>
        /// O Windows avisa logo que o mouse saiu, porque o de verdade nao esta na grade, e o realce sumiria antes da
        /// pintura. Ligado, esse aviso nao chega.
        /// </summary>
        public bool SegurarMouse { get; set; }

        private Contagem Atual { get; set; } = new Contagem();

        /// <summary>Passa a escutar os controles criados depois: uma aba so ganha os dela quando abre.</summary>
        public void Incluir(Control raiz)
        {
            foreach (Control controle in AppMedido.Todos(raiz).Where(controle => controle.IsHandleCreated))
            {
                if (_escutados.Add(controle))
                {
                    controle.Invalidated += AoInvalidar;
                    _escutas.Add(new Escuta(this, controle));
                }
            }
        }

        /// <summary>O que foi contado ate aqui; o que vier depois ja e da proxima medida.</summary>
        public Contagem Zerar()
        {
            Contagem contada = Atual;
            Atual = new Contagem();
            return contada;
        }

        private void AoInvalidar(object remetente, InvalidateEventArgs argumentos)
        {
            Atual.InvalidateNaJanela++;
            if (remetente == _matriz)
            {
                Atual.InvalidateNaMatriz++;
                Atual.AreaInvalidada = Math.Max(Atual.AreaInvalidada, Porcentagem(argumentos.InvalidRect));
            }
        }

        private double Porcentagem(Rectangle area)
        {
            Rectangle cliente = _matriz.ClientRectangle;
            Rectangle parte = Rectangle.Intersect(area, cliente);
            return cliente.IsEmpty ? 0 : 100.0 * parte.Width * parte.Height / ((double)cliente.Width * cliente.Height);
        }

        internal sealed class Contagem
        {
            public int InvalidateNaMatriz;
            public int InvalidateNaJanela;
            public int PinturasDaMatriz;
            public int PinturasNaJanela;
            public double AreaInvalidada;
            public double AreaPintada;
            public double MilissegundosPintandoAMatriz;
        }

        private sealed class Escuta : NativeWindow
        {
            private readonly Contador _dono;
            private readonly bool _daMatriz;

            public Escuta(Contador dono, Control controle)
            {
                _dono = dono;
                _daMatriz = controle == dono._matriz;
                AssignHandle(controle.Handle);
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == Nativo.WmMouseLeave && _daMatriz && _dono.SegurarMouse)
                {
                    return;
                }

                if (m.Msg != Nativo.WmPaint)
                {
                    base.WndProc(ref m);
                    return;
                }

                Contagem atual = _dono.Atual;
                atual.PinturasNaJanela++;
                if (!_daMatriz)
                {
                    base.WndProc(ref m);
                    return;
                }

                Nativo.GetUpdateRect(m.HWnd, out Nativo.Retangulo area, false);
                atual.PinturasDaMatriz++;
                atual.AreaPintada += _dono.Porcentagem(Rectangle.FromLTRB(area.Esquerda, area.Topo, area.Direita, area.Base));
                _dono.MatrizVaiPintar?.Invoke(_dono, EventArgs.Empty);
                long inicio = Stopwatch.GetTimestamp();
                base.WndProc(ref m);
                atual.MilissegundosPintandoAMatriz += (Stopwatch.GetTimestamp() - inicio) * 1000.0 / Stopwatch.Frequency;
            }
        }
    }
}
