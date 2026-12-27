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
        }

        /// <summary>Ordem das chamadas ao audio, ao agendador e ao descarte dos services.</summary>
        public List<string> Chamadas { get; } = new List<string>();

        public CenarioDeGrade Base { get; } = new CenarioDeGrade();

        public AudioDaTelaFalso Audio { get; }

        public AgendadorFalso Agendador { get; }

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
                Registro,
                Base.Relogio,
                Caminhos,
                Mensageiro,
                () => Chamadas.Add("descartar"));

            EsconderDaTela(aplicativo);
            return aplicativo;
        }

        /// <summary>Fora da area visivel, para os testes nao piscarem na tela de quem os roda.</summary>
        public static void EsconderDaTela(AplicativoNaBandeja aplicativo)
        {
            aplicativo.Janela.StartPosition = FormStartPosition.Manual;
            aplicativo.Janela.Location = new Point(-20000, -20000);
            aplicativo.Janela.ShowInTaskbar = false;
        }

        public TelaDeGrade CriarTelaDeGrade()
        {
            TelaDeGrade tela = new TelaDeGrade(Base.Grade, Base.Configuracao, Base.Relogio, Mensageiro);
            Base.Configuracao.ConfiguracaoAlterada += (remetente, argumentos) => tela.Atualizar();
            tela.Atualizar();
            return tela;
        }

        public TelaDeConfiguracaoGlobal CriarTelaDeConfiguracao()
        {
            TelaDeConfiguracaoGlobal tela =
                new TelaDeConfiguracaoGlobal(Base.Configuracao, Audio, Caminhos, Mensageiro);
            tela.RecarregarListas();
            return tela;
        }

        public EstadoDaCelula Estado(DiaDaSemana dia)
        {
            return Base.Grade.ObterEstadoDaCelula(Base.Primeiro, dia);
        }
    }
}
