using System;
using PadelAlarm.Desktop.Telas;

namespace PadelAlarm.Tests.Interface
{
    /// <summary>Guarda o que os presenters mandaram mostrar.</summary>
    internal sealed class ConfiguracaoGlobalViewFalsa : ITelaDeConfiguracaoGlobalView
    {
        /// <summary>O campo da tela avisa toda mudanca, tambem a que veio do presenter.</summary>
        public Action AoMudarMinutos { get; set; }

        public bool Descartada { get; set; }

        public int MinutosDigitados { get; private set; }

        public int Volume { get; set; }

        public bool PreFinalLigado { get; private set; }

        public bool FinalLigado { get; private set; }

        public string ForaDoPreFinal { get; private set; }

        public string ForaDoFinal { get; private set; }

        public EscolhaDeLista SomPreFinal { get; private set; }

        public EscolhaDeLista SomFinal { get; private set; }

        public EscolhaDeLista SaidaDaMusica { get; private set; }

        public EscolhaDeLista SaidaDoBip { get; private set; }

        public string EfeitoDasSaidas { get; private set; }

        public bool AlertaDasSaidas { get; private set; }

        public string ValorDoVolume { get; private set; }

        public string SituacaoDoVolume { get; private set; }

        public string SituacaoDoSom { get; private set; }

        public string BotoesDeTeste { get; private set; }

        public string BotaoDeAdicionar { get; private set; }

        public int ThreadDosBotoes { get; private set; }

        public int Travas { get; private set; }

        public int Atualizacoes { get; private set; }

        public void Digitar(int minutos)
        {
            MinutosDigitados = minutos;
            AoMudarMinutos();
        }

        public void MostrarBipsLigados(bool preFinal, bool final)
        {
            Atualizacoes++;
            PreFinalLigado = preFinal;
            FinalLigado = final;
        }

        public void MostrarMinutos(int minutos)
        {
            if (MinutosDigitados != minutos)
            {
                Digitar(minutos);
            }
        }

        public void MostrarForaDoPadrao(string preFinal, string final)
        {
            ForaDoPreFinal = preFinal;
            ForaDoFinal = final;
        }

        public void MostrarSons(EscolhaDeLista preFinal, EscolhaDeLista final)
        {
            SomPreFinal = preFinal;
            SomFinal = final;
        }

        public void MostrarBotoesDeTeste(string texto, bool habilitados)
        {
            BotoesDeTeste = Descrever(texto, habilitados);
        }

        public void MostrarBotaoDeAdicionar(string texto, bool habilitado)
        {
            BotaoDeAdicionar = Descrever(texto, habilitado);
        }

        public void MostrarSituacaoDoSom(string situacao)
        {
            SituacaoDoSom = situacao;
        }

        public void MostrarSaidas(EscolhaDeLista musica, EscolhaDeLista bip)
        {
            SaidaDaMusica = musica;
            SaidaDoBip = bip;
        }

        public void MostrarEfeitoDasSaidas(string efeito, bool alerta)
        {
            EfeitoDasSaidas = efeito;
            AlertaDasSaidas = alerta;
        }

        public void MostrarValorDoVolume(string valor)
        {
            ValorDoVolume = valor;
        }

        public void MostrarSituacaoDoVolume(string situacao)
        {
            SituacaoDoVolume = situacao;
        }

        public void MostrarTrava()
        {
            Travas++;
        }

        private string Descrever(string texto, bool habilitado)
        {
            ThreadDosBotoes = Environment.CurrentManagedThreadId;
            return texto + (habilitado ? string.Empty : " (desabilitado)");
        }
    }
}
