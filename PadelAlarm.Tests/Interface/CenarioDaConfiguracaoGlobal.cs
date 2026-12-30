using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Telas;

namespace PadelAlarm.Tests.Interface
{
    /// <summary>Presenters da configuracao geral com view e temporizadores falsos: sem janela e sem thread de tela.</summary>
    internal sealed class CenarioDaConfiguracaoGlobal
    {
        private readonly List<TemporizadorFalso> _temporizadores = new List<TemporizadorFalso>();

        public CenarioDaConfiguracaoGlobal()
        {
            Presenter = new TelaDeConfiguracaoGlobalPresenter(
                View,
                Interface.Base.Configuracao,
                Interface.Audio,
                Interface.CadastroDeSons,
                Interface.Seletor,
                Interface.Mensageiro,
                Interface.ModoEdicao,
                espera =>
                {
                    _temporizadores.Add(new TemporizadorFalso(espera));
                    return _temporizadores.Last();
                });
            View.AoMudarMinutos = Presenter.Minutagem.MinutosMudaram;
            Interface.ModoEdicao.Ligar();
            Presenter.RecarregarListas();
        }

        public CenarioDaInterface Interface { get; } = new CenarioDaInterface();

        public ConfiguracaoGlobalViewFalsa View { get; } = new ConfiguracaoGlobalViewFalsa();

        public TelaDeConfiguracaoGlobalPresenter Presenter { get; }

        public TemporizadorFalso DosMinutos
        {
            get { return _temporizadores.Single(temporizador => temporizador.Espera == 1500); }
        }

        public TemporizadorFalso DoVolume
        {
            get { return _temporizadores.Single(temporizador => temporizador.Espera == 600); }
        }

        public ConfiguracaoBip Padrao
        {
            get { return Interface.Base.Configuracao.Atual.PadraoGlobal; }
        }

        public ConfiguracaoDeAudio Audio
        {
            get { return Interface.Base.Configuracao.Atual.Audio; }
        }

        public int Gravacoes
        {
            get { return Interface.Base.Repository.QuantidadeDeGravacoes; }
        }

        public void MoverVolume(int volume)
        {
            View.Volume = volume;
            Presenter.Volume.VolumeMudou();
        }

        public static string ObterSelecionada(EscolhaDeLista escolha)
        {
            return escolha.Opcoes[escolha.Selecionada].Texto;
        }
    }
}
