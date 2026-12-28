using System;
using System.Windows.Forms;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Uma aba da janela principal.</summary>
    internal class TelaBase : UserControl
    {
        protected TelaBase(IMensageiro mensageiro, ModoEdicao modoEdicao)
        {
            Mensageiro = mensageiro;
            ModoEdicao = modoEdicao;
            Dock = DockStyle.Fill;
            BackColor = Aparencia.Fundo;
        }

        public event EventHandler ResultadoAlterado;

        /// <summary>O que a ultima acao fez, para a janela mostrar na faixa do Modo Edicao.</summary>
        public string Resultado { get; private set; } = string.Empty;

        protected IMensageiro Mensageiro { get; }

        protected ModoEdicao ModoEdicao { get; }

        /// <summary>Le de novo o estado dos services.</summary>
        public virtual void Atualizar()
        {
        }

        /// <summary>A roda do mouse foi girada com o foco fora da tela, por exemplo no botao da aba.</summary>
        public virtual void Rolar(int delta)
        {
            if (VerticalScroll.Visible)
            {
                RolagemDoPai.Mover(this, delta);
            }
        }

        /// <summary>Toda acao que muda alguma coisa passa por aqui, venha do mouse, do teclado ou do leitor de tela.</summary>
        protected void SeEditando(Action acao)
        {
            if (ModoEdicao.Ligado)
            {
                acao();
            }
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

        protected void MostrarResultado(string texto)
        {
            Resultado = texto;
            ResultadoAlterado?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>A janela pode ir para a bandeja com o dialogo aberto; sem o modo ele tambem nao pode gravar.</summary>
        protected void MostrarDialogo(Form dialogo)
        {
            EventHandler fechar = (remetente, argumentos) => dialogo.Close();
            ModoEdicao.Alterado += fechar;
            try
            {
                dialogo.ShowDialog(this);
            }
            finally
            {
                ModoEdicao.Alterado -= fechar;
            }
        }

        /// <summary>Chamado pelas telas que alteram algo, depois de criar os controles.</summary>
        protected void AplicarTrava()
        {
            AplicarTrava(this);
        }

        private void AplicarTrava(Control pai)
        {
            foreach (Control controle in pai.Controls)
            {
                ITravavel travavel = controle as ITravavel;
                if (travavel != null)
                {
                    travavel.Travado = !ModoEdicao.Ligado;
                }
                else
                {
                    AplicarTrava(controle);
                }
            }
        }
    }
}
