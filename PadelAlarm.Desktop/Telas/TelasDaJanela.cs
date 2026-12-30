using System.Diagnostics.CodeAnalysis;
using PadelAlarm.Core.Application;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Coordena as telas das abas: quais existem e o que cada uma precisa fazer, e quando.</summary>
    [SuppressMessage(
        "Design", "CA1001", Justification = "As telas sao filhas do conteudo das abas, e a janela as descarta.")]
    internal sealed class TelasDaJanela
    {
        private readonly IMensageiro _mensageiro;
        private readonly ModoEdicao _modoEdicao;
        private readonly AbasDaJanela _abas;
        private readonly TelaDeGrade _grade;
        private readonly TelaDeCadastro _cadastro;
        private readonly TelaDeConfiguracaoGlobal _configuracaoGlobal;
        private readonly TelaDeLog _log;

        public TelasDaJanela(
            AbasDaJanela abas,
            IConfiguracaoService configuracaoService,
            IGradeService gradeService,
            IAudioService audioService,
            ICadastroDeSons cadastroDeSons,
            IRegistroDeBips registro,
            IRelogio relogio,
            CaminhosDoApp caminhos,
            IMensageiro mensageiro,
            ISeletorDeArquivo seletor,
            ModoEdicao modoEdicao)
        {
            _abas = abas;
            _mensageiro = mensageiro;
            _modoEdicao = modoEdicao;
            _grade = new TelaDeGrade(gradeService, configuracaoService, relogio, mensageiro, modoEdicao);
            _cadastro = new TelaDeCadastro(gradeService, configuracaoService, relogio, mensageiro, modoEdicao);
            _configuracaoGlobal = new TelaDeConfiguracaoGlobal(
                configuracaoService, audioService, cadastroDeSons, seletor, caminhos, mensageiro, modoEdicao);
            _log = new TelaDeLog(registro, relogio, mensageiro, modoEdicao);
        }

        /// <summary>Separado do construtor: a janela precisa ja ter a fonte e a escala definidas.</summary>
        public void AdicionarAsAbas()
        {
            _abas.Adicionar(Textos.AbaGrade, _grade);
            _abas.Adicionar(Textos.AbaCadastro, _cadastro);
            _abas.Adicionar(Textos.AbaConfiguracao, _configuracaoGlobal);
            _abas.Adicionar(Textos.AbaRegistro, _log);
            _abas.Adicionar(Textos.AbaRegras, new TelaDeRegras(_mensageiro, _modoEdicao));
        }

        /// <summary>Algo mudou nos services. O registro se atualiza ao ser aberto e a cada bip.</summary>
        public void Atualizar()
        {
            _abas.AtualizarOuAdiar(_grade);
            _abas.AtualizarOuAdiar(_cadastro);
            _abas.AtualizarOuAdiar(_configuracaoGlobal);
        }

        public void AtualizarDepoisDoBip()
        {
            _abas.AtualizarOuAdiar(_grade);
            _log.Atualizar();
        }

        /// <summary>A aba escolhida acabou de aparecer, por troca de aba ou porque a janela abriu.</summary>
        public void PrepararAtual()
        {
            _configuracaoGlobal.TentarGravarPendencias();
            if (_abas.Atual == _configuracaoGlobal)
            {
                _configuracaoGlobal.RecarregarListas();
            }
            else if (_abas.Atual == _log)
            {
                _log.Atualizar();
            }
        }

        public void CentralizarGrade()
        {
            _abas.AtualizarSeAtrasada(_grade);
            _grade.CentralizarAgora();
        }

        /// <summary>Lanca excecao se nao conseguir gravar.</summary>
        public void GravarPendencias()
        {
            _configuracaoGlobal.GravarPendencias();
        }
    }
}
