using System;
using System.Windows.Forms;
using PadelAlarm.Desktop.Desenho;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Uma aba da janela principal.</summary>
    internal class TelaBase : UserControl
    {
        protected TelaBase(IMensageiro mensageiro)
        {
            Mensageiro = mensageiro;
            Dock = DockStyle.Fill;
            BackColor = Aparencia.Fundo;
        }

        protected IMensageiro Mensageiro { get; }

        /// <summary>Le de novo o estado dos services.</summary>
        public virtual void Atualizar()
        {
        }

        /// <summary>
        /// Os services lancam excecao quando recusam ou nao conseguem gravar, e mantem o estado anterior. A tela
        /// mostra o motivo e volta a exibir o que esta valendo.
        /// </summary>
        protected bool Tentar(Action acao)
        {
            try
            {
                acao();
                return true;
            }
            catch (Exception falha)
            {
                Atualizar();
                Mensageiro.Informar(DescricaoDeErro.Descrever(falha));
                return false;
            }
        }
    }
}
