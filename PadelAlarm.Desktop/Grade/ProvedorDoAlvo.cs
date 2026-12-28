using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Forms;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>Uma parte da matriz para o UI Automation. Nome, estado e acao vem todos do AcessoDoAlvo.</summary>
    internal sealed class ProvedorDoAlvo
        : StandardOleMarshalObject, IRawElementProviderFragment, IInvokeProvider, IToggleProvider
    {
        private readonly ProvedorDaMatriz _raiz;
        private readonly int _indice;

        public ProvedorDoAlvo(ProvedorDaMatriz raiz, AcessoDoAlvo acesso, int indice)
        {
            _raiz = raiz;
            Acesso = acesso;
            _indice = indice;
        }

        public AcessoDoAlvo Acesso { get; }

        public ProviderOptions ProviderOptions
        {
            get { return ProviderOptions.ServerSideProvider | ProviderOptions.UseComThreading; }
        }

        public IRawElementProviderSimple HostRawElementProvider
        {
            get { return null; }
        }

        public IRawElementProviderFragmentRoot FragmentRoot
        {
            get { return _raiz; }
        }

        public Rect BoundingRectangle
        {
            get
            {
                System.Drawing.Rectangle area = Acesso.Bounds;
                return new Rect(area.X, area.Y, area.Width, area.Height);
            }
        }

        public ToggleState ToggleState
        {
            get
            {
                AccessibleStates estado = Acesso.State;
                if ((estado & AccessibleStates.Mixed) != 0)
                {
                    return ToggleState.Indeterminate;
                }

                return (estado & AccessibleStates.Checked) != 0 ? ToggleState.On : ToggleState.Off;
            }
        }

        public object GetPatternProvider(int patternId)
        {
            bool alterna = Acesso.Role == AccessibleRole.CheckButton && patternId == TogglePatternIdentifiers.Pattern.Id;
            bool abre = Acesso.Role == AccessibleRole.PushButton && patternId == InvokePatternIdentifiers.Pattern.Id;
            return alterna || abre ? this : null;
        }

        public object GetPropertyValue(int propertyId)
        {
            if (propertyId == AutomationElementIdentifiers.NameProperty.Id)
            {
                return Acesso.Name;
            }

            if (propertyId == AutomationElementIdentifiers.AutomationIdProperty.Id)
            {
                return Acesso.Identificador;
            }

            if (propertyId == AutomationElementIdentifiers.HelpTextProperty.Id)
            {
                return Acesso.Description;
            }

            if (propertyId == AutomationElementIdentifiers.ControlTypeProperty.Id)
            {
                return ObterTipo().Id;
            }

            if (propertyId == AutomationElementIdentifiers.IsOffscreenProperty.Id)
            {
                return (Acesso.State & AccessibleStates.Offscreen) != 0;
            }

            if (propertyId == AutomationElementIdentifiers.IsEnabledProperty.Id)
            {
                return true;
            }

            return null;
        }

        public IRawElementProviderFragment Navigate(NavigateDirection direction)
        {
            switch (direction)
            {
                case NavigateDirection.Parent:
                    return _raiz;
                case NavigateDirection.NextSibling:
                    return _raiz.ObterFilho(_indice + 1);
                case NavigateDirection.PreviousSibling:
                    return _raiz.ObterFilho(_indice - 1);
                default:
                    return null;
            }
        }

        public int[] GetRuntimeId()
        {
            return new[] { AutomationInteropProvider.AppendRuntimeId, _indice + 1 };
        }

        public IRawElementProviderSimple[] GetEmbeddedFragmentRoots()
        {
            return null;
        }

        public void SetFocus()
        {
            _raiz.SetFocus();
        }

        public void Invoke()
        {
            Acesso.DoDefaultAction();
        }

        public void Toggle()
        {
            Acesso.DoDefaultAction();
        }

        private ControlType ObterTipo()
        {
            switch (Acesso.Role)
            {
                case AccessibleRole.CheckButton:
                    return ControlType.CheckBox;
                case AccessibleRole.PushButton:
                    return ControlType.Button;
                default:
                    return ControlType.Text;
            }
        }
    }
}
