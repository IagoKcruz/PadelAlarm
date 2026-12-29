using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    public sealed class AgendadorService : IAgendador
    {
        /// <summary>Atraso maximo, em relacao a hora marcada, para um bip ainda fazer sentido na quadra.</summary>
        public static readonly TimeSpan ToleranciaDeAtraso = TimeSpan.FromSeconds(60);

        private static readonly TimeSpan IntervaloPadrao = TimeSpan.FromSeconds(1);

        // Muito acima de qualquer som de aviso: so serve para um audio travado aparecer no log.
        private static readonly TimeSpan LimiteDeReproducaoPadrao = TimeSpan.FromMinutes(5);

        // Com a pilha da placa-mae gasta, o relogio salta anos de uma vez; listar cada bip perdido inundaria o log.
        private static readonly TimeSpan BuscaMaxima = TimeSpan.FromDays(1);

        // Quando ha bip, o marcador e gravado na hora; isto so limita o que se perde sem bip nenhum no meio.
        private static readonly TimeSpan IntervaloDoMarcador = TimeSpan.FromSeconds(30);

        private static readonly TimeSpan MemoriaDeTocados = TimeSpan.FromDays(7);

        private readonly IGradeService _gradeService;
        private readonly IConfiguracaoService _configuracaoService;
        private readonly IAudioService _audioService;
        private readonly IRegistroDeBips _registro;
        private readonly IRelogio _relogio;
        private readonly IMarcadorDeVerificacao _marcador;
        private readonly TimeSpan _intervalo;
        private readonly TimeSpan _limiteDeReproducao;
        private readonly Timer _timer;
        private readonly CancellationTokenSource _desligamento = new CancellationTokenSource();

        // Protege so os campos abaixo. Nunca chamar outro servico com ela tomada: AplicarReset avisa a UI, que pode
        // estar esperando esta mesma trava em Pausar.
        private readonly object _trava = new object();
        private bool _iniciado;
        private bool _jaIniciou;
        private bool _pausado;
        private bool _descartado;
        private DateTime _verificadoAte;
        private DateTime _pausadoAte;
        private DateTime? _abertoEm;

        // Usados apenas dentro de Verificar, que nunca roda em paralelo.
        private readonly HashSet<Tuple<TipoBip, DateTime>> _tocados = new HashSet<Tuple<TipoBip, DateTime>>();
        private DateTime _marcadoEm;
        private Type _ultimaFalha;
        private int _verificando;

        public AgendadorService(
            IGradeService gradeService,
            IConfiguracaoService configuracaoService,
            IAudioService audioService,
            IRegistroDeBips registro,
            IRelogio relogio,
            IMarcadorDeVerificacao marcador)
            : this(
                gradeService,
                configuracaoService,
                audioService,
                registro,
                relogio,
                marcador,
                IntervaloPadrao,
                LimiteDeReproducaoPadrao)
        {
        }

        internal AgendadorService(
            IGradeService gradeService,
            IConfiguracaoService configuracaoService,
            IAudioService audioService,
            IRegistroDeBips registro,
            IRelogio relogio,
            IMarcadorDeVerificacao marcador,
            TimeSpan intervalo,
            TimeSpan limiteDeReproducao)
        {
            _gradeService = gradeService;
            _configuracaoService = configuracaoService;
            _audioService = audioService;
            _registro = registro;
            _relogio = relogio;
            _marcador = marcador;
            _intervalo = intervalo;
            _limiteDeReproducao = limiteDeReproducao;
            _timer = new Timer(estado => Verificar(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }

        public event EventHandler<BipTocadoEventArgs> BipTocado;

        public bool Pausado
        {
            get
            {
                lock (_trava)
                {
                    return _pausado;
                }
            }
        }

        public void Iniciar()
        {
            lock (_trava)
            {
                if (_descartado)
                {
                    throw new ObjectDisposedException(nameof(AgendadorService));
                }

                if (_iniciado)
                {
                    return;
                }

                _iniciado = true;
                DateTime agora = _relogio.Agora;
                _verificadoAte = ObterInstanteAnterior(agora);
                if (!_jaIniciou)
                {
                    // Retoma de onde a execucao anterior parou, para o que venceu com o app fechado nao sumir calado.
                    _jaIniciou = true;
                    DateTime? marcado = _marcador.Ler();
                    if (marcado < _verificadoAte)
                    {
                        _verificadoAte = marcado.Value;
                        _abertoEm = agora;
                    }
                }

                // A primeira verificacao, com o reset da abertura, ja sai fora da thread da UI.
                _timer.Change(_intervalo < TimeSpan.Zero ? _intervalo : TimeSpan.Zero, _intervalo);
            }
        }

        public void Parar()
        {
            lock (_trava)
            {
                if (_iniciado)
                {
                    _iniciado = false;
                    _timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
                }
            }
        }

        public void Pausar()
        {
            lock (_trava)
            {
                _pausado = true;
            }
        }

        public void Retomar()
        {
            lock (_trava)
            {
                if (_pausado)
                {
                    _pausado = false;
                    _pausadoAte = _relogio.Agora;
                }
            }
        }

        public void Dispose()
        {
            lock (_trava)
            {
                if (_descartado)
                {
                    return;
                }

                _descartado = true;
                _iniciado = false;
                _timer.Dispose();
            }

            // Interrompe o som em andamento para o audio devolver o volume da musica antes de o app fechar.
            _desligamento.Cancel();
        }

        /// <summary>Um tick. A Task termina quando os bips disparados nele terminam; o timer nao espera por ela.</summary>
        internal Task Verificar()
        {
            if (Interlocked.Exchange(ref _verificando, 1) == 1)
            {
                return Task.CompletedTask;
            }

            Task reproducoes = Task.CompletedTask;
            try
            {
                if (EstaIniciado())
                {
                    // Os bips vem antes do reset: ao acordar de madrugada, a alteracao de ontem ainda vale para ontem.
                    reproducoes = DispararBips();
                    _gradeService.AplicarReset();
                    _ultimaFalha = null;
                }
            }
            catch (Exception falha)
            {
                RegistrarFalhaDaVerificacao(falha);
            }
            finally
            {
                Volatile.Write(ref _verificando, 0);
            }

            return reproducoes;
        }

        private static DateTime ObterInstanteAnterior(DateTime momento)
        {
            // ObterBips exclui o inicio do intervalo; sem isto o bip marcado para este exato momento se perderia.
            return momento.AddTicks(-1);
        }

        private bool EstaIniciado()
        {
            lock (_trava)
            {
                return _iniciado;
            }
        }

        private Task DispararBips()
        {
            DateTime agora;
            DateTime verificadoAte;
            lock (_trava)
            {
                agora = _relogio.Agora;
                if (agora < _verificadoAte)
                {
                    // O relogio voltou: segue a partir da hora nova; _tocados impede a repeticao.
                    _verificadoAte = ObterInstanteAnterior(agora);
                }

                if (_pausadoAte > agora)
                {
                    _pausadoAte = DateTime.MinValue;
                }

                verificadoAte = _verificadoAte;
            }

            bool saltoLongo = agora - verificadoAte > BuscaMaxima;
            IReadOnlyList<Bip> bips = _gradeService.ObterBips(saltoLongo ? agora - BuscaMaxima : verificadoAte, agora);

            bool pausado;
            DateTime pausadoAte;
            DateTime? abertoEm;
            lock (_trava)
            {
                // Avanca antes de tocar: uma falha daqui em diante nao pode repetir o bip no proximo tick.
                _verificadoAte = agora;
                pausado = _pausado;
                pausadoAte = _pausadoAte;
                abertoEm = _abertoEm;
                _abertoEm = null;
            }

            Marcar(agora, bips.Count > 0);
            if (saltoLongo)
            {
                _registro.RegistrarFalha(
                    (abertoEm.HasValue
                        ? "O PadelAlarm ficou fechado por mais de 24 horas. "
                        : "O PC ficou suspenso ou o relógio mudou por mais de 24 horas. ")
                    + "Os bips anteriores às últimas 24 horas não tocaram e não estão listados.");
            }

            List<Task> reproducoes = new List<Task>();
            foreach (Bip bip in bips)
            {
                string motivo = ObterMotivoDoDescarte(
                    bip, agora, pausado || bip.Momento <= pausadoAte, bip.Momento < abertoEm);
                if (motivo == null)
                {
                    _tocados.RemoveWhere(tocado => tocado.Item2 < bip.Momento - MemoriaDeTocados);
                    _tocados.Add(Tuple.Create(bip.Tipo, bip.Momento));
                    reproducoes.Add(TocarAsync(bip, agora));
                }
                else
                {
                    _registro.RegistrarBipDescartado(bip, motivo);
                }
            }

            return Task.WhenAll(reproducoes);
        }

        /// <summary>
        /// Antes de tocar, pelo mesmo motivo de _verificadoAte: se o app cair durante o som, reabrir nao o repete.
        /// </summary>
        private void Marcar(DateTime agora, bool houveBip)
        {
            if (houveBip || agora < _marcadoEm || agora - _marcadoEm >= IntervaloDoMarcador)
            {
                _marcador.Gravar(agora);
                _marcadoEm = agora;
            }
        }

        private string ObterMotivoDoDescarte(Bip bip, DateTime agora, bool venceuNaPausa, bool venceuComAppFechado)
        {
            if (_tocados.Contains(Tuple.Create(bip.Tipo, bip.Momento)))
            {
                return "já tinha tocado antes de o relógio do PC ser atrasado";
            }

            if (venceuNaPausa)
            {
                return "o PadelAlarm estava pausado";
            }

            if (agora - bip.Momento <= ToleranciaDeAtraso)
            {
                return null;
            }

            return venceuComAppFechado
                ? "o PadelAlarm estava fechado"
                : "passou da hora; o PC estava suspenso ou o relógio foi adiantado";
        }

        private async Task TocarAsync(Bip bip, DateTime tocadoEm)
        {
            if (!await TentarTocarAsync(bip).ConfigureAwait(false))
            {
                return;
            }

            _registro.RegistrarBipTocado(bip, tocadoEm);
            try
            {
                BipTocado?.Invoke(this, new BipTocadoEventArgs(bip, tocadoEm));
            }
            catch (Exception falha)
            {
                _registro.RegistrarFalha("A tela não foi avisada do bip: " + falha.Message);
            }
        }

        private async Task<bool> TentarTocarAsync(Bip bip)
        {
            try
            {
                using (CancellationTokenSource cancelamento =
                    CancellationTokenSource.CreateLinkedTokenSource(_desligamento.Token))
                {
                    CancellationToken token = cancelamento.Token;

                    // Task.Run porque o audio pode bloquear antes do primeiro await, e isso atrasaria o relogio. Quem
                    // cancela e o proprio audio, para ter a chance de devolver o volume da musica.
                    Task reproducao = Task.Run(
                        () => _audioService.TocarBipAsync(bip.Som, _configuracaoService.Atual.Audio, token),
                        CancellationToken.None);
                    Task primeira = await Task
                        .WhenAny(reproducao, Task.Delay(_limiteDeReproducao, _desligamento.Token))
                        .ConfigureAwait(false);

                    if (primeira != reproducao && !_desligamento.IsCancellationRequested)
                    {
                        cancelamento.Cancel();
                        throw new TimeoutException("o áudio não terminou dentro do limite de tempo");
                    }

                    await reproducao.ConfigureAwait(false);
                    return true;
                }
            }
            catch (OperationCanceledException) when (_desligamento.IsCancellationRequested)
            {
                _registro.RegistrarBipDescartado(bip, "interrompido porque o programa foi desligado");
            }
            catch (Exception falha)
            {
                _registro.RegistrarFalha(
                    "Não tocou o " + DescricaoDeBip.Descrever(bip) + " (" + bip.Som + "): " + falha.Message);
            }

            return false;
        }

        private void RegistrarFalhaDaVerificacao(Exception falha)
        {
            // O tick e de 1 segundo: um disco cheio geraria milhares de linhas iguais.
            if (_ultimaFalha != falha.GetType())
            {
                _ultimaFalha = falha.GetType();
                _registro.RegistrarFalha("Erro ao verificar os bips: " + falha.Message);
            }
        }
    }
}
