using System;
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using PadelAlarm.Desktop.Controles;

namespace PadelAlarm.Desktop.Acessibilidade
{
    /// <summary>Botao de navegacao: conta qual aba esta aberta e aceita tanto Select quanto Invoke.</summary>
    internal sealed class ProvedorDeAba : ProvedorDeControle, ISelectionItemProvider, IInvokeProvider
    {
        private readonly Botao _botao;

        public ProvedorDeAba(Botao botao)
            : base(botao, ControlType.TabItem)
        {
            _botao = botao;
        }

        public bool IsSelected
        {
            get { return _botao.Selecionado; }
        }

        public IRawElementProviderSimple SelectionContainer
        {
            get { return null; }
        }

        public override object GetPatternProvider(int patternId)
        {
            return patternId == SelectionItemPatternIdentifiers.Pattern.Id
                || patternId == InvokePatternIdentifiers.Pattern.Id
                    ? this
                    : null;
        }

        public void Select()
        {
            ExigirHabilitado();
            _botao.PerformClick();
        }

        public void Invoke()
        {
            Select();
        }

        public void AddToSelection()
        {
            Select();
        }

        public void RemoveFromSelection()
        {
            throw new InvalidOperationException("Sempre ha uma aba aberta.");
        }
    }
}
