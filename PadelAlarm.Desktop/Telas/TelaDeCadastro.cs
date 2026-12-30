using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>O molde da semana: a lista de horarios e o botao que os leva para os dias.</summary>
    internal sealed class TelaDeCadastro : TelaBase
    {
        private readonly IGradeService _gradeService;
        private readonly IConfiguracaoService _configuracaoService;
        private readonly IRelogio _relogio;
        private readonly Panel _lista = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
        private readonly Label _vazio;

        public TelaDeCadastro(
            IGradeService gradeService,
            IConfiguracaoService configuracaoService,
            IRelogio relogio,
            IMensageiro mensageiro,
            ModoEdicao modoEdicao)
            : base(mensageiro, modoEdicao)
        {
            _gradeService = gradeService;
            _configuracaoService = configuracaoService;
            _relogio = relogio;

            Botao adicionar = Aparencia.CriarBotao(Textos.AdicionarHorario, EstiloDeBotao.Primario);
            adicionar.Click += (remetente, argumentos) => SeEditando(() => AbrirCadastro(null));
            Botao replicar = Aparencia.CriarBotao(Textos.ConfigurarParaOsDias);
            replicar.Click += (remetente, argumentos) => ReplicarParaSemana();

            FlowLayoutPanel barra = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = new Padding(0, 0, 0, 8)
            };
            barra.Controls.Add(adicionar);
            barra.Controls.Add(replicar);
            barra.Controls.Add(new Label
            {
                Text = Textos.CadastroExplicacao,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                ForeColor = Aparencia.TextoSecundario,
                Margin = new Padding(6, 3, 3, 3)
            });

            _lista.Name = "ListaDeHorarios";
            _lista.AccessibleName = Textos.LeitorHorariosCadastrados;
            _vazio = new Label
            {
                Name = "ListaVazia",
                Text = Textos.CadastroVazio,
                AutoSize = true,
                ForeColor = Aparencia.TextoSecundario,
                Location = new Point(8, 12)
            };

            Cartao cartao = new Cartao { Dock = DockStyle.Fill, Padding = new Padding(12, 6, 8, 10) };
            cartao.Controls.Add(_lista);
            Controls.Add(cartao);
            Controls.Add(barra);

            modoEdicao.Alterado += (remetente, argumentos) => AplicarTrava();
            AplicarTrava();
        }

        internal IEnumerable<LinhaDoCadastro> Linhas
        {
            get { return _lista.Controls.OfType<LinhaDoCadastro>().OrderBy(linha => linha.Item.Horario.Inicio); }
        }

        public override void Atualizar()
        {
            IReadOnlyList<ItemDoCadastro> itens = ItemDoCadastro.Listar(_configuracaoService.Atual, _relogio.Agora);
            if (!Linhas.Select(linha => linha.Item.Horario.Id).SequenceEqual(itens.Select(item => item.Horario.Id)))
            {
                RecriarLinhas(itens);
                return;
            }

            // Sem recriar: a grade grava a cada clique e os botoes daqui perderiam o foco.
            foreach (LinhaDoCadastro linha in _lista.Controls.OfType<LinhaDoCadastro>())
            {
                linha.Mostrar(itens.First(item => item.Horario.Id == linha.Item.Horario.Id));
            }
        }

        public override void Rolar(int delta)
        {
            RolagemDoPai.Mover(_lista, delta);
        }

        internal void ReplicarParaSemana()
        {
            SeEditando(() =>
            {
                if (Tentar(_gradeService.ReplicarParaSemana))
                {
                    MostrarResultado(_configuracaoService.Atual.Grade.Horarios.Count == 0
                        ? Textos.CadastreHorariosPrimeiro
                        : Textos.HorariosConfigurados);
                }
            });
        }

        internal void RestaurarPadrao(Horario horario)
        {
            SeEditando(() =>
            {
                ResultadoDoLote resultado = null;
                if (Tentar(() => resultado = _gradeService.RestaurarPadraoDoHorario(horario.Id)))
                {
                    MostrarResultado(DescricaoDaAlteracaoDeBip.AcrescentarTravadas(
                        Modelo.Preencher(Textos.HorarioSeguePadraoGlobal, horario), resultado));
                }
            });
        }

        internal void Remover(Horario horario)
        {
            SeEditando(() =>
            {
                List<DiaDaSemana> travados = ObterDiasTravados(horario.Id);
                if (travados.Count > 0)
                {
                    Mensageiro.Informar(DescricaoDeErro.DescreverTravada(horario, travados));
                    return;
                }

                bool confirmado = Mensageiro.Confirmar(
                    Modelo.Preencher(Textos.PerguntaRemoverHorario, horario), Textos.Remover);

                // De novo: a janela pode ter ido para a bandeja com a pergunta aberta.
                if (confirmado && ModoEdicao.Ligado && Tentar(() => _gradeService.RemoverHorario(horario.Id)))
                {
                    MostrarResultado(Modelo.Preencher(Textos.HorarioRemovido, horario));
                }
            });
        }

        private List<DiaDaSemana> ObterDiasTravados(int horarioId)
        {
            return Calendario.DiasDaSemana
                .Where(dia => _gradeService.ObterEstadoDaCelula(horarioId, dia)?.CadeadoFechado == true)
                .ToList();
        }

        private void RecriarLinhas(IReadOnlyList<ItemDoCadastro> itens)
        {
            _lista.SuspendLayout();
            foreach (Control antigo in _lista.Controls.Cast<Control>().Where(controle => controle != _vazio).ToList())
            {
                _lista.Controls.Remove(antigo);

                // Adiado: quem pediu a mudanca pode ser um botao desta linha, ainda no meio do clique.
                DescartarDepois(antigo);
            }

            _lista.Controls.Remove(_vazio);
            if (itens.Count == 0)
            {
                _lista.Controls.Add(_vazio);
            }

            // Com Dock Top, o ultimo adicionado fica em cima.
            foreach (ItemDoCadastro item in itens.Reverse())
            {
                _lista.Controls.Add(CriarLinha(item));
            }

            AjustarOrdemDoTab(itens.Count);
            _lista.ResumeLayout(true);
            AplicarTrava();
        }

        private void AjustarOrdemDoTab(int quantidade)
        {
            foreach (LinhaDoCadastro linha in _lista.Controls.OfType<LinhaDoCadastro>())
            {
                linha.TabIndex = quantidade - _lista.Controls.GetChildIndex(linha);
            }
        }

        private void DescartarDepois(Control controle)
        {
            if (IsHandleCreated)
            {
                BeginInvoke((Action)controle.Dispose);
            }
            else
            {
                controle.Dispose();
            }
        }

        private LinhaDoCadastro CriarLinha(ItemDoCadastro item)
        {
            LinhaDoCadastro linha = new LinhaDoCadastro();
            linha.Mostrar(item);
            linha.Alterar += (remetente, argumentos) => SeEditando(() => AbrirCadastro(linha.Item.Horario));
            linha.Restaurar += (remetente, argumentos) => RestaurarPadrao(linha.Item.Horario);
            linha.Remover += (remetente, argumentos) => Remover(linha.Item.Horario);
            return linha;
        }

        private void AbrirCadastro(Horario horario)
        {
            using (DialogoDeHorario dialogo =
                new DialogoDeHorario(_gradeService, _configuracaoService, Mensageiro, horario))
            {
                MostrarDialogo(dialogo);
                if (dialogo.Gravou)
                {
                    MostrarResultado(horario == null
                        ? Textos.HorariosAdicionados
                        : DescricaoDaAlteracaoDeBip.AcrescentarTravadas(
                            Textos.HorarioAlterado, dialogo.ResultadoNosDias));
                }
            }
        }
    }
}
