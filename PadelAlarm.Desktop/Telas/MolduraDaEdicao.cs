using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>
    /// Barra amarela em volta de tudo enquanto o Modo Edicao estiver ligado. Ela ocupa a margem do conteudo: se a
    /// grade estreitasse, perderia as legendas.
    /// </summary>
    internal sealed class MolduraDaEdicao
    {
        private readonly Panel _conteudo;
        private readonly List<Panel> _barras = new List<Panel>();
        private int _recuo;

        public MolduraDaEdicao(Panel conteudo)
        {
            _conteudo = conteudo;
        }

        public IReadOnlyList<Control> Barras
        {
            get { return _barras; }
        }

        /// <summary>A ordem de entrada na janela decide o encaixe do Dock.</summary>
        public void AdicionarEm(Control.ControlCollection controles)
        {
            Adicionar(controles, DockStyle.Left);
            Adicionar(controles, DockStyle.Right);
            Adicionar(controles, DockStyle.Bottom);
        }

        public void Mostrar(bool ligado)
        {
            _barras.ForEach(barra => barra.Visible = ligado);
            DescontarDoConteudo(ligado ? _barras[0].Width : 0);
        }

        private void Adicionar(Control.ControlCollection controles, DockStyle lado)
        {
            Panel barra = new Panel { Dock = lado, Size = new Size(5, 5), BackColor = Aparencia.Edicao, Visible = false };
            _barras.Add(barra);
            controles.Add(barra);
        }

        private void DescontarDoConteudo(int recuo)
        {
            int diferenca = recuo - _recuo;
            Padding margem = _conteudo.Padding;
            _conteudo.Padding = new Padding(
                margem.Left - diferenca, margem.Top, margem.Right - diferenca, margem.Bottom - diferenca);
            _recuo = recuo;
        }
    }
}
