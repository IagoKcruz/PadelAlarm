using System.Globalization;
using System.Windows.Forms;

namespace PadelAlarm.Desktop.Controles
{
    internal sealed class AcessoDaBarraDeVolume : Control.ControlAccessibleObject
    {
        private readonly BarraDeVolume _barra;

        public AcessoDaBarraDeVolume(BarraDeVolume barra)
            : base(barra)
        {
            _barra = barra;
        }

        public override string Value
        {
            get
            {
                return _barra.Valor.ToString(CultureInfo.InvariantCulture);
            }

            set
            {
                int valor;
                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out valor))
                {
                    _barra.Mover(valor);
                }
            }
        }
    }
}
