using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Automation;
using System.Windows.Forms;
using PadelAlarm.Desktop.Acessibilidade;

namespace PadelAlarm.Desktop.Controles
{
    /// <summary>NumericUpDown que pode ser travado sem ficar cinza.</summary>
    internal sealed class CampoNumerico : NumericUpDown, ITravavel, IValorAjustavel
    {
        private int _confirmado;
        private ProvedorDeValor _provedor;

        public bool Travado
        {
            get
            {
                return ReadOnly;
            }

            set
            {
                ReadOnly = value;

                // Somente leitura, o Windows pintaria o campo de cinza.
                BackColor = Color.White;
            }
        }

        /// <summary>
        /// O que esta escrito agora, dentro dos limites. Ler Value no meio da digitacao reescreveria o texto do
        /// usuario.
        /// </summary>
        public int ValorDigitado
        {
            get
            {
                int digitado;
                return int.TryParse(Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out digitado)
                    ? Math.Max((int)Minimum, Math.Min((int)Maximum, digitado))
                    : _confirmado;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (!RespostaDeAutomacao.Responder(this, ref m, () => _provedor = _provedor ?? new ProvedorDeValor(this, this, ControlType.Spinner)))
            {
                base.WndProc(ref m);
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            // Quem o leitor de tela encontra e o campo de texto de dentro, que nasce sem nome.
            Control texto = Controls.Cast<Control>().First(controle => controle is TextBoxBase);
            texto.AccessibleName = AccessibleName;
            texto.Name = Name + "Texto";
        }

        int IValorAjustavel.MenorValor
        {
            get { return (int)Minimum; }
        }

        int IValorAjustavel.MaiorValor
        {
            get { return (int)Maximum; }
        }

        int IValorAjustavel.ValorAtual
        {
            get { return ValorDigitado; }
        }

        void IValorAjustavel.Ajustar(int valor)
        {
            if (!Travado)
            {
                Value = valor;
            }
        }

        public override void UpButton()
        {
            if (!Travado)
            {
                base.UpButton();
            }
        }

        public override void DownButton()
        {
            if (!Travado)
            {
                base.DownButton();
            }
        }

        protected override void OnValueChanged(EventArgs e)
        {
            _confirmado = (int)Value;
            base.OnValueChanged(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (Travado)
            {
                RolagemDoPai.Rolar(this, e);
                return;
            }

            base.OnMouseWheel(e);
        }
    }
}
