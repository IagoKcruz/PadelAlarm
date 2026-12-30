using System.Windows.Forms;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Cartao das saidas de audio: a da musica, a dos bips e o efeito da escolha.</summary>
    internal sealed class CartaoDasSaidas : Cartao, IDispositivosView
    {
        private readonly ComboBox _saidaDaMusica = PecasDaConfiguracao.CriarLista(Textos.LeitorSaidaDaMusica);
        private readonly ComboBox _saidaDoBip = PecasDaConfiguracao.CriarLista(Textos.LeitorSaidaDosBips);
        private readonly Label _efeito = PecasDaConfiguracao.CriarExplicacao(string.Empty);

        /// <summary>Separado do construtor para a tela montar os cartoes na ordem em que aparecem.</summary>
        public Cartao Montar()
        {
            _efeito.Name = "EfeitoDasSaidas";
            return PecasDaConfiguracao.MontarSecao(
                this,
                Textos.SecaoSaidas,
                Textos.SecaoSaidasExplicacao,
                new Label { Text = Textos.SaidaDaMusica, AutoSize = true },
                _saidaDaMusica,
                PecasDaConfiguracao.CriarExplicacao(Textos.SaidaDaMusicaExplicacao),
                new Label { Text = Textos.SaidaDosBips, AutoSize = true, Margin = new Padding(3, 8, 3, 0) },
                _saidaDoBip,
                _efeito);
        }

        public void LigarEventos(DispositivosPresenter presenter)
        {
            _saidaDaMusica.SelectionChangeCommitted += (remetente, argumentos) =>
                presenter.EscolherSaidaDaMusica(PecasDaConfiguracao.ObterSelecionado(_saidaDaMusica));
            _saidaDoBip.SelectionChangeCommitted += (remetente, argumentos) =>
                presenter.EscolherSaidaDoBip(PecasDaConfiguracao.ObterSelecionado(_saidaDoBip));
        }

        public void MostrarSaidas(EscolhaDeLista musica, EscolhaDeLista bip)
        {
            PecasDaConfiguracao.Preencher(_saidaDaMusica, musica);
            PecasDaConfiguracao.Preencher(_saidaDoBip, bip);
        }

        public void MostrarEfeitoDasSaidas(string efeito, bool alerta)
        {
            _efeito.ForeColor = alerta ? Aparencia.TextoDeAviso : Aparencia.TextoSecundario;
            _efeito.Text = efeito;
        }
    }
}
