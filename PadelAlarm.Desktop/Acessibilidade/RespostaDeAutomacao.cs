using System;
using System.Windows.Automation.Provider;
using System.Windows.Forms;

namespace PadelAlarm.Desktop.Acessibilidade
{
    /// <summary>
    /// Entrega o provedor de UI Automation dos controles proprios. O padrao do WinForms adivinha as acoes de fora do
    /// processo, e em controle desenhado por codigo elas aparecem e somem.
    /// </summary>
    internal static class RespostaDeAutomacao
    {
        private const int WmGetObject = 0x003D;

        /// <returns>Falso se a mensagem nao for o pedido do provedor.</returns>
        public static bool Responder(Control controle, ref Message mensagem, Func<IRawElementProviderSimple> obterProvedor)
        {
            // Os 32 bits de baixo: em 64 bits o Windows manda o identificador sem estender o sinal.
            if (mensagem.Msg != WmGetObject
                || unchecked((int)mensagem.LParam.ToInt64()) != AutomationInteropProvider.RootObjectId)
            {
                return false;
            }

            mensagem.Result = AutomationInteropProvider.ReturnRawElementProvider(
                controle.Handle, mensagem.WParam, mensagem.LParam, obterProvedor());
            return true;
        }
    }
}
