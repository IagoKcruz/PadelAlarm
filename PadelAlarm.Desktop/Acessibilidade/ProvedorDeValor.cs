using System;
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Forms;

namespace PadelAlarm.Desktop.Acessibilidade
{
    /// <summary>Barra de volume e campo de minutos.</summary>
    internal sealed class ProvedorDeValor : ProvedorDeControle, IRangeValueProvider
    {
        private readonly IValorAjustavel _valor;

        public ProvedorDeValor(Control controle, IValorAjustavel valor, ControlType tipo)
            : base(controle, tipo)
        {
            _valor = valor;
        }

        public double Value
        {
            get { return _valor.ValorAtual; }
        }

        public bool IsReadOnly
        {
            get { return _valor.Travado; }
        }

        public double Minimum
        {
            get { return _valor.MenorValor; }
        }

        public double Maximum
        {
            get { return _valor.MaiorValor; }
        }

        public double SmallChange
        {
            get { return 1; }
        }

        public double LargeChange
        {
            get { return 5; }
        }

        public override object GetPatternProvider(int patternId)
        {
            return patternId == RangeValuePatternIdentifiers.Pattern.Id ? this : null;
        }

        public void SetValue(double value)
        {
            ExigirHabilitado();
            if (value < Minimum || value > Maximum)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            // Travado, o proprio controle ignora, como faz com o mouse e o teclado.
            _valor.Ajustar((int)Math.Round(value));
        }
    }
}
