using System.Windows.Forms;

namespace PadelAlarm.Desktop.Controles
{
    /// <summary>Conta para o leitor de tela qual aba esta aberta e se o Modo Edicao esta ligado.</summary>
    internal sealed class AcessoDoBotao : ButtonBase.ButtonBaseAccessibleObject
    {
        private readonly Botao _botao;

        public AcessoDoBotao(Botao botao)
            : base(botao)
        {
            _botao = botao;
        }

        public override AccessibleStates State
        {
            get
            {
                if (!_botao.Selecionado)
                {
                    return base.State;
                }

                return base.State | (_botao.AccessibleRole == AccessibleRole.CheckButton
                    ? AccessibleStates.Checked
                    : AccessibleStates.Selected);
            }
        }
    }
}
