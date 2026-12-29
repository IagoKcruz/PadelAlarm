using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Bandeja;
using PadelAlarm.Desktop.Telas;
using PadelAlarm.Tests.Apoio;

namespace PadelAlarm.Tests.Interface
{
    /// <summary>Services reais do Core sobre o CenarioDeGrade; audio, agendador e mensagens sao dubles.</summary>
    internal sealed class CenarioDaInterface
    {
        public CenarioDaInterface()
        {
            Audio = new AudioDaTelaFalso(Chamadas);
            Agendador = new AgendadorFalso(Chamadas);
            CadastroDeSons = new CadastroDeSonsFalso(Audio);
        }

        /// <summary>Ordem das chamadas ao audio, ao agendador e ao descarte dos services.</summary>
        public List<string> Chamadas { get; } = new List<string>();

        public CenarioDeGrade Base { get; } = new CenarioDeGrade();

        public AudioDaTelaFalso Audio { get; }

        public AgendadorFalso Agendador { get; }

        public CadastroDeSonsFalso CadastroDeSons { get; }

        public SeletorDeArquivoFalso Seletor { get; } = new SeletorDeArquivoFalso();

        /// <summary>Das telas criadas soltas. No aplicativo inteiro, use Janela.ModoEdicao.</summary>
        public ModoEdicao ModoEdicao { get; } = new ModoEdicao();

        public MensageiroFalso Mensageiro { get; } = new MensageiroFalso();

        public RegistroEmMemoria Registro { get; } = new RegistroEmMemoria();

        public CaminhosDoApp Caminhos { get; } = new CaminhosDoApp(@"C:\PadelAlarm");

        public AplicativoNaBandeja CriarAplicativo()
        {
            AplicativoNaBandeja aplicativo = new AplicativoNaBandeja(
                Base.Configuracao,
                Base.Grade,
                Agendador,
                Audio,
                CadastroDeSons,
                Registro,
                Base.Relogio,
                Caminhos,
                Mensageiro,
                Seletor,
                () => Chamadas.Add("descartar"));

            EsconderDaTela(aplicativo);
            return aplicativo;
        }

        /// <summary>Como se o config.json fosse de uma versao mais nova.</summary>
        public void Protegido()
        {
            Base.Configuracao.Alterar(atual => atual.ComAudio(ConfiguracaoDeAudio.CriarComVolumeDesconhecido()));
            Base.Repository.Proteger();
        }

        /// <summary>Fora da area visivel, para os testes nao piscarem na tela de quem os roda.</summary>
        public static void EsconderDaTela(AplicativoNaBandeja aplicativo)
        {
            aplicativo.Janela.StartPosition = FormStartPosition.Manual;
            aplicativo.Janela.Location = new Point(-20000, -20000);
            aplicativo.Janela.ShowInTaskbar = false;
        }

        /// <param name="editando">Como o app abre, o modo estaria desligado; quase todo teste quer agir na tela.</param>
        public TelaDeGrade CriarTelaDeGrade(bool editando = true)
        {
            TelaDeGrade tela =
                new TelaDeGrade(Base.Grade, Base.Configuracao, Base.Relogio, Mensageiro, ModoEdicao);
            DefinirModo(editando);
            Base.Configuracao.ConfiguracaoAlterada += (remetente, argumentos) => tela.Atualizar();
            tela.Atualizar();
            return tela;
        }

        public TelaDeCadastro CriarTelaDeCadastro(bool editando = true)
        {
            TelaDeCadastro tela =
                new TelaDeCadastro(Base.Grade, Base.Configuracao, Base.Relogio, Mensageiro, ModoEdicao);
            DefinirModo(editando);
            Base.Configuracao.ConfiguracaoAlterada += (remetente, argumentos) => tela.Atualizar();
            tela.Atualizar();
            return tela;
        }

        public TelaDeConfiguracaoGlobal CriarTelaDeConfiguracao(bool editando = true)
        {
            TelaDeConfiguracaoGlobal tela = new TelaDeConfiguracaoGlobal(
                Base.Configuracao, Audio, CadastroDeSons, Seletor, Caminhos, Mensageiro, ModoEdicao);
            DefinirModo(editando);
            tela.RecarregarListas();
            return tela;
        }

        public EstadoDaCelula Estado(DiaDaSemana dia)
        {
            return Base.Grade.ObterEstadoDaCelula(Base.Primeiro, dia);
        }

        private void DefinirModo(bool editando)
        {
            if (editando)
            {
                ModoEdicao.Ligar();
            }
            else
            {
                ModoEdicao.Desligar();
            }
        }
    }
}
