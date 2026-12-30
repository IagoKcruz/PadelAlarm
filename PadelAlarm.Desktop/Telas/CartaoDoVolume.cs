using System;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Cartao da barrinha do volume da musica.</summary>
    internal sealed class CartaoDoVolume : Cartao, IVolumeView
    {
        private readonly BarraDeVolume _barra = new BarraDeVolume
        {
            AccessibleName = Textos.VolumeDaMusica,
            Maximo = ConfiguracaoDeAudio.VolumeMaximo,
            Size = new Size(350, 32),
            Margin = new Padding(0, 6, 10, 3)
        };

        private readonly Label _valor = new Label
        {
            AutoSize = true,
            Font = Aparencia.CriarFonteForte(15F),
            Margin = new Padding(3, 6, 3, 0)
        };

        private readonly Label _situacao = PecasDaConfiguracao.CriarExplicacao(string.Empty);

        public int Volume
        {
            get { return _barra.Valor; }
            set { _barra.Valor = value; }
        }

        /// <summary>Separado do construtor para a tela montar os cartoes na ordem em que aparecem.</summary>
        public Cartao Montar()
        {
            _valor.Name = "ValorDoVolume";
            _situacao.Name = "SituacaoDoVolume";
            return PecasDaConfiguracao.MontarSecao(
                this,
                Textos.VolumeDaMusica,
                Textos.SecaoVolumeExplicacao,
                PecasDaConfiguracao.CriarLinha(_barra, _valor),
                _situacao);
        }

        public void LigarEventos(VolumePresenter presenter, Action aoSoltar)
        {
            _barra.Movida += (remetente, argumentos) => presenter.VolumeMudou();
            _barra.MouseUp += (remetente, argumentos) => aoSoltar();
        }

        public void MostrarValorDoVolume(string valor)
        {
            _valor.Text = valor;
        }

        public void MostrarSituacaoDoVolume(string situacao)
        {
            _situacao.Text = situacao;
        }
    }
}
