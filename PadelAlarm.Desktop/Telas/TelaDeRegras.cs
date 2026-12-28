using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Como o app se comporta, por extenso. So leitura.</summary>
    internal sealed class TelaDeRegras : TelaBase
    {
        private const int LarguraDoTexto = 500;

        public TelaDeRegras(IMensageiro mensageiro, ModoEdicao modoEdicao)
            : base(mensageiro, modoEdicao)
        {
            AutoScroll = true;
            FlowLayoutPanel colunas = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
            colunas.Controls.Add(CriarColuna(
                CriarRegra(
                    "Cadeado aberto",
                    false,
                    "O que você ligar ou desligar vale só até o dia acabar. Na virada do dia, tudo volta ao normal "
                        + "sozinho, com os bips marcados de novo. A célula fica azul e mostra \"só 1 dia\"."),
                CriarRegra(
                    "Cadeado fechado",
                    true,
                    "Os bips ficam como você deixou, toda semana, até você clicar no cadeado de novo. A virada do dia não "
                        + "mexe. \"Desativar dia\", \"Desativar manhã\" e \"Desativar tarde\" também não mexem em célula "
                        + "com cadeado fechado. Ao abrir o cadeado, a alteração é desfeita na hora."),
                CriarRegra(
                    "O que é temporário",
                    null,
                    "•  Ligar ou desligar bips em uma célula com o cadeado aberto.\n"
                        + "•  Desativar o dia, a manhã ou a tarde: volta quando o dia acaba.\n"
                        + "•  Pausar os bips: volta a tocar se o programa for aberto de novo."),
                CriarRegra(
                    "O que fica gravado",
                    null,
                    "•  A lista de horários e a configuração geral.\n"
                        + "•  Bips de célula com cadeado fechado.\n"
                        + "•  Horário ou minutos próprios de um dia (faixa violeta): valem toda semana, com cadeado aberto "
                        + "ou fechado, até você clicar em \"Voltar ao molde\".\n"
                        + "•  Tudo o que for aplicado com \"Sim\" em \"aplicar a todos\".")));
            colunas.Controls.Add(CriarColuna(
                CriarRegra(
                    "\"Aplicar a todos\" passa por cima do cadeado",
                    null,
                    "Nos 3 pontinhos da célula, \"aplicar a todos os dias deste horário\" muda a linha inteira, e "
                        + "\"aplicar a todos os dias e horários\" muda a grade inteira. Os dois mudam também as células com "
                        + "cadeado fechado. O cadeado continua fechado, mas com o valor novo."),
                CriarRegra(
                    "Horários do mesmo dia não podem se sobrepor",
                    null,
                    "Dentro de um dia, um horário não pode começar antes de o outro acabar. O programa recusa e diz com "
                        + "qual horário bateu. Mudar a terça não afeta os outros dias."),
                CriarRegra(
                    "Manhã, tarde e noite",
                    null,
                    "Vale a hora em que o horário começa naquele dia. Manhã é antes das 12:00, tarde é das 12:00 até "
                        + "antes das 18:00 e noite é das 18:00 em diante. Nem \"Desativar manhã\" nem \"Desativar tarde\" "
                        + "mexem na noite."),
                CriarRegra(
                    "Modo Edição",
                    null,
                    "Desligado, nenhum clique muda nada. O programa sempre abre com ele desligado, e ele se desliga "
                        + "quando a janela é fechada. Ligado, uma faixa amarela aparece em todas as abas."),
                CriarRegra(
                    "Fechar a janela não desliga o PadelAlarm",
                    null,
                    "Ele continua rodando e tocando os bips, com o ícone perto do relógio do Windows. Clique no ícone "
                        + "para abrir a janela de novo. Para encerrar de verdade, clique no ícone com o botão direito e "
                        + "escolha \"Desligar programa\": aí nenhum bip toca até ele ser aberto de novo."),
                CriarRegra(
                    "Bip que venceu com o programa fechado",
                    null,
                    "Ao abrir, ele ainda toca se o atraso for de até 1 minuto. Passou disso, não toca: só fica anotado "
                        + "em \"Registro de bips\".")));
            Controls.Add(colunas);
        }

        private static FlowLayoutPanel CriarColuna(params Control[] regras)
        {
            FlowLayoutPanel coluna = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };
            coluna.Controls.AddRange(regras);
            return coluna;
        }

        /// <param name="cadeado">Desenha o cadeado ao lado do titulo: fechado, aberto ou nenhum.</param>
        private static Cartao CriarRegra(string titulo, bool? cadeado, string texto)
        {
            FlowLayoutPanel cabecalho = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Margin = new Padding(0, 0, 0, 4)
            };
            if (cadeado.HasValue)
            {
                Label simbolo = new Label { Size = new Size(26, 26), Margin = new Padding(0, 0, 4, 0) };
                simbolo.Paint += (remetente, argumentos) =>
                    DesenhoDeCadeado.Desenhar(argumentos.Graphics, simbolo.ClientRectangle, cadeado.Value);
                cabecalho.Controls.Add(simbolo);
            }

            cabecalho.Controls.Add(new Label
            {
                Text = titulo,
                AutoSize = true,
                Font = Aparencia.CriarFonteForte(11F),
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 0, 3, 0)
            });

            FlowLayoutPanel conteudo = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                MinimumSize = new Size(LarguraDoTexto + 10, 0),
                Location = new Point(16, 12)
            };
            conteudo.Controls.Add(cabecalho);
            conteudo.Controls.Add(new Label
            {
                Text = texto,
                AutoSize = true,
                MaximumSize = new Size(LarguraDoTexto, 0),
                Margin = new Padding(3, 0, 3, 0)
            });

            Cartao cartao = new Cartao
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0, 0, 16, 12),
                Margin = new Padding(0, 0, 14, 12),
                // Sem o prefixo, o cartao "Modo Edicao" teria o mesmo nome do botao do cabecalho.
                Name = "Regra" + Identificador.Criar(titulo),
                AccessibleName = titulo
            };
            cartao.Controls.Add(conteudo);
            return cartao;
        }
    }
}
