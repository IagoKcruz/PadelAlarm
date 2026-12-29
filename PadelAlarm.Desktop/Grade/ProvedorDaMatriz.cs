using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>
    /// A matriz para o UI Automation. O AcessoDaMatriz sozinho nao basta: o cliente gerenciado
    /// (System.Windows.Automation) nao desce nos filhos de um AccessibleObject de WinForms.
    /// StandardOleMarshalObject com UseComThreading faz as chamadas chegarem na thread da tela.
    /// </summary>
    internal sealed class ProvedorDaMatriz : StandardOleMarshalObject, IRawElementProviderFragmentRoot
    {
        private readonly MatrizDaGrade _matriz;
        private readonly AcessoDaMatriz _acesso;
        private AcessoDoAlvo[] _acessos;
        private ProvedorDoAlvo[] _filhos = Array.Empty<ProvedorDoAlvo>();

        public ProvedorDaMatriz(MatrizDaGrade matriz)
        {
            _matriz = matriz;
            _acesso = (AcessoDaMatriz)matriz.AccessibilityObject;
        }

        public ProviderOptions ProviderOptions
        {
            get { return ProviderOptions.ServerSideProvider | ProviderOptions.UseComThreading; }
        }

        public IRawElementProviderSimple HostRawElementProvider
        {
            get { return AutomationInteropProvider.HostProviderFromHandle(_matriz.Handle); }
        }

        public IRawElementProviderFragmentRoot FragmentRoot
        {
            get { return this; }
        }

        public Rect BoundingRectangle
        {
            // Vazio: o Windows usa os limites da janela.
            get { return Rect.Empty; }
        }

        private ProvedorDoAlvo[] Filhos
        {
            get
            {
                AcessoDoAlvo[] acessos = _acesso.Filhos;
                if (!ReferenceEquals(acessos, _acessos))
                {
                    _acessos = acessos;
                    _filhos = acessos.Select((acesso, indice) => new ProvedorDoAlvo(this, acesso, indice)).ToArray();
                }

                return _filhos;
            }
        }

        public object GetPatternProvider(int patternId)
        {
            return null;
        }

        public object GetPropertyValue(int propertyId)
        {
            if (propertyId == AutomationElementIdentifiers.NameProperty.Id)
            {
                return _matriz.AccessibleName;
            }

            if (propertyId == AutomationElementIdentifiers.AutomationIdProperty.Id)
            {
                return _matriz.Name;
            }

            return propertyId == AutomationElementIdentifiers.ControlTypeProperty.Id ? ControlType.Group.Id : (object)null;
        }

        public IRawElementProviderFragment Navigate(NavigateDirection direction)
        {
            // Pai e irmaos sao outras janelas, que o Windows ja conhece.
            switch (direction)
            {
                case NavigateDirection.FirstChild:
                    return Filhos.FirstOrDefault();
                case NavigateDirection.LastChild:
                    return Filhos.LastOrDefault();
                default:
                    return null;
            }
        }

        public int[] GetRuntimeId()
        {
            return null;
        }

        public IRawElementProviderSimple[] GetEmbeddedFragmentRoots()
        {
            return null;
        }

        public void SetFocus()
        {
            _matriz.Focus();
        }

        public IRawElementProviderFragment ElementProviderFromPoint(double x, double y)
        {
            AcessoDoAlvo acesso = _acesso.HitTest((int)x, (int)y) as AcessoDoAlvo;
            return acesso == null
                ? (IRawElementProviderFragment)this
                : Filhos.FirstOrDefault(filho => ReferenceEquals(filho.Acesso, acesso));
        }

        public IRawElementProviderFragment GetFocus()
        {
            return null;
        }

        internal IRawElementProviderFragment ObterFilho(int indice)
        {
            return Filhos.ElementAtOrDefault(indice);
        }
    }
}
