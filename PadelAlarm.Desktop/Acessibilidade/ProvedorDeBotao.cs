using System;
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using PadelAlarm.Desktop.Controles;

namespace PadelAlarm.Desktop.Acessibilidade
{
    internal sealed class ProvedorDeBotao : ProvedorDeControle, IInvokeProvider
    {
        private readonly Botao _botao;

        public ProvedorDeBotao(Botao botao)
            : base(botao, ControlType.Button)
        {
            _botao = botao;
        }

        public override object GetPatternProvider(int patternId)
        {
            return patternId == InvokePatternIdentifiers.Pattern.Id ? this : null;
        }

        public void Invoke()
        {
            ExigirHabilitado();

            // Adiado: varios botoes abrem um dialogo, e quem chamou ficaria esperando ele fechar.
            _botao.BeginInvoke((Action)_botao.PerformClick);
        }
    }
}
