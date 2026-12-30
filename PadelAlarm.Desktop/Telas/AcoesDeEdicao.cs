using System;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>O caminho de toda acao que muda alguma coisa, igual para as telas e para os presenters.</summary>
    internal sealed class AcoesDeEdicao
    {
        private readonly ModoEdicao _modoEdicao;
        private readonly Action _atualizar;

        /// <param name="atualizar">Volta a mostrar o que esta valendo.</param>
        public AcoesDeEdicao(IMensageiro mensageiro, ModoEdicao modoEdicao, Action atualizar)
        {
            Mensageiro = mensageiro;
            _modoEdicao = modoEdicao;
            _atualizar = atualizar;
        }

        public IMensageiro Mensageiro { get; }

        public bool Ligado
        {
            get { return _modoEdicao.Ligado; }
        }

        public void Atualizar()
        {
            _atualizar();
        }

        public void SeEditando(Action acao)
        {
            if (Ligado)
            {
                acao();
            }
        }

        /// <summary>
        /// Os services lancam excecao quando recusam ou nao conseguem gravar, e mantem o estado anterior. A tela
        /// mostra o motivo e volta a exibir o que esta valendo.
        /// </summary>
        public bool Tentar(Action acao)
        {
            try
            {
                acao();
                return true;
            }
            catch (Exception falha)
            {
                _atualizar();
                Mensageiro.Informar(DescricaoDeErro.Descrever(falha));
                return false;
            }
        }

        /// <summary>Para controles que ja mostram a escolha nova: sem o modo, voltam para o que esta valendo.</summary>
        public bool TentarSeEditando(Action acao)
        {
            if (Ligado)
            {
                return Tentar(acao);
            }

            _atualizar();
            return false;
        }
    }
}
