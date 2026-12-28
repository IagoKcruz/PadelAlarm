using System;
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Forms;

namespace PadelAlarm.Desktop.Acessibilidade
{
    /// <summary>Chave e botao do Modo Edicao.</summary>
    internal sealed class ProvedorDeAlternancia : ProvedorDeControle, IToggleProvider
    {
        private readonly ButtonBase _controle;
        private readonly Func<bool> _ligado;

        public ProvedorDeAlternancia(ButtonBase controle, Func<bool> ligado)
            : base(controle, ControlType.CheckBox)
        {
            _controle = controle;
            _ligado = ligado;
        }

        public ToggleState ToggleState
        {
            get { return _ligado() ? ToggleState.On : ToggleState.Off; }
        }

        public override object GetPatternProvider(int patternId)
        {
            return patternId == TogglePatternIdentifiers.Pattern.Id ? this : null;
        }

        public void Toggle()
        {
            ExigirHabilitado();

            // Termina no OnClick do controle, onde esta a trava do Modo Edicao.
            _controle.AccessibilityObject.DoDefaultAction();
        }
    }
}
