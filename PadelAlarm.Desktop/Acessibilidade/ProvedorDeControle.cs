using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Forms;

namespace PadelAlarm.Desktop.Acessibilidade
{
    /// <summary>
    /// Base dos provedores de um controle inteiro; limites, foco e vizinhos o Windows ja sabe. Com
    /// StandardOleMarshalObject e UseComThreading as chamadas chegam na thread da tela.
    /// </summary>
    internal abstract class ProvedorDeControle : StandardOleMarshalObject, IRawElementProviderSimple
    {
        private readonly Control _controle;
        private readonly ControlType _tipo;

        protected ProvedorDeControle(Control controle, ControlType tipo)
        {
            _controle = controle;
            _tipo = tipo;
        }

        public ProviderOptions ProviderOptions
        {
            get { return ProviderOptions.ServerSideProvider | ProviderOptions.UseComThreading; }
        }

        public IRawElementProviderSimple HostRawElementProvider
        {
            get { return AutomationInteropProvider.HostProviderFromHandle(_controle.Handle); }
        }

        public object GetPropertyValue(int propertyId)
        {
            if (propertyId == AutomationElementIdentifiers.NameProperty.Id)
            {
                return string.IsNullOrEmpty(_controle.AccessibleName) ? _controle.Text : _controle.AccessibleName;
            }

            if (propertyId == AutomationElementIdentifiers.AutomationIdProperty.Id)
            {
                return _controle.Name;
            }

            return propertyId == AutomationElementIdentifiers.ControlTypeProperty.Id ? _tipo.Id : (object)null;
        }

        public abstract object GetPatternProvider(int patternId);

        protected void ExigirHabilitado()
        {
            if (!_controle.Enabled)
            {
                throw new ElementNotEnabledException();
            }
        }
    }
}
