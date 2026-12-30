using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;
using PadelAlarm.Desktop.Grade;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    internal sealed class TelaDeGrade : TelaBase, ITelaDeGradeView
    {
        private readonly IGradeService _gradeService;
        private readonly IConfiguracaoService _configuracaoService;
        private readonly TelaDeGradePresenter _presenter;
        private readonly MatrizDaGrade _matriz = new MatrizDaGrade { Dock = DockStyle.Fill };
        private readonly ContextMenuStrip _menuDaCelula = Aparencia.CriarMenu();

        private Point _posicaoDoClique;

        public TelaDeGrade(
            IGradeService gradeService,
            IConfiguracaoService configuracaoService,
            IRelogio relogio,
            IMensageiro mensageiro,
            ModoEdicao modoEdicao)
            : base(mensageiro, modoEdicao)
        {
            _gradeService = gradeService;
            _configuracaoService = configuracaoService;
            _menuDaCelula.AccessibleName = Textos.LeitorOpcoesDaCelula;

            Cartao cartao = new Cartao { Dock = DockStyle.Fill, Padding = new Padding(8, 6, 4, 8) };
            cartao.Controls.Add(_matriz);
            Controls.Add(cartao);

            _presenter = new TelaDeGradePresenter(
                this, gradeService, configuracaoService, relogio, mensageiro, modoEdicao);
            _matriz.AlvoAcionado += (remetente, argumentos) => Acionar(argumentos.Alvo, argumentos.Posicao);
        }

        internal MatrizDaGrade Matriz
        {
            get { return _matriz; }
        }

        internal ToolStripItemCollection ItensDoMenu
        {
            get { return _menuDaCelula.Items; }
        }

        public override void Atualizar()
        {
            _presenter.Atualizar();
        }

        /// <summary>Leva a rolagem ao horario em andamento ou, no intervalo, ao proximo.</summary>
        public void CentralizarAgora()
        {
            _presenter.CentralizarAgora();
        }

        public override void Rolar(int delta)
        {
            _matriz.Rolar(delta);
        }

        internal void Acionar(AlvoDaMatriz alvo, Point posicao)
        {
            _posicaoDoClique = posicao;
            _presenter.Acionar(alvo);
        }

        internal static string DescreverHorarioDoDia(Horario anterior, EstadoDaCelula atual, DiaDaSemana dia)
        {
            return TelaDeGradePresenter.DescreverHorarioDoDia(anterior, atual, dia);
        }

        void ITelaDeGradeView.MostrarGrade(
            IReadOnlyList<LinhaDaMatriz> linhas,
            DiaDaSemana hoje,
            HorarioNaData emAndamento)
        {
            _matriz.Mostrar(linhas, hoje, emAndamento);
        }

        void ITelaDeGradeView.MostrarNoMeio(int horarioId)
        {
            _matriz.Centralizar(horarioId);
        }

        void ITelaDeGradeView.MostrarModo(bool editavel)
        {
            _matriz.Editavel = editavel;
        }

        void ITelaDeGradeView.MostrarMenu(MenuDaCelula menu)
        {
            _menuDaCelula.Items.Clear();
            _menuDaCelula.Items.Add(new ToolStripLabel(menu.Titulo)
            {
                Name = "CelulaDoMenu",
                ForeColor = Aparencia.TextoSecundario,
                Padding = new Padding(4, 5, 4, 5)
            });
            AdicionarItem(menu.TextoDeMudarPeriodo, Textos.LeitorMudarPeriodo, menu.MudarPeriodo);
            AdicionarItem(Textos.MenuConfigurarBips, Textos.LeitorConfigurarBips, menu.ConfigurarBips);
            _menuDaCelula.Items.Add(new ToolStripSeparator());
            AdicionarItem(menu.TextoDeVoltarAoMolde, Textos.VoltarAoMolde, menu.VoltarAoMolde).Enabled =
                menu.PodeVoltarAoMolde;
            _menuDaCelula.Show(_matriz, _posicaoDoClique);
        }

        void ITelaDeGradeView.FecharMenu()
        {
            _menuDaCelula.Close();
        }

        void ITelaDeGradeView.MostrarResultado(string texto)
        {
            MostrarResultado(texto);
        }

        bool ITelaDeGradeView.MostrarDialogoDeHorario(Horario horario, DiaDaSemana dia)
        {
            using (DialogoDeHorario dialogo =
                new DialogoDeHorario(_gradeService, _configuracaoService, Mensageiro, horario, dia))
            {
                MostrarDialogo(dialogo);
                return dialogo.Gravou;
            }
        }

        string ITelaDeGradeView.MostrarDialogoDoBip(int horarioId, DiaDaSemana dia)
        {
            using (DialogoDoBip dialogo =
                new DialogoDoBip(_gradeService, _configuracaoService, Mensageiro, horarioId, dia))
            {
                MostrarDialogo(dialogo);
                return dialogo.Gravou ? dialogo.OndeAplicou : null;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _menuDaCelula.Dispose();
            }

            base.Dispose(disposing);
        }

        private ToolStripItem AdicionarItem(string texto, string nome, Action acao)
        {
            ToolStripItem item = _menuDaCelula.Items.Add(texto, null, (remetente, argumentos) => acao());
            item.AccessibleName = nome;
            return item;
        }
    }
}
