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

        private static readonly TimeSpan MemoriaDeTocados = TimeSpan.FromDays(7);

        private readonly IGradeService _gradeService;
        private readonly IConfiguracaoService _configuracaoService;
        private readonly IAudioService _audioService;
        private readonly IRegistroDeBips _registro;
        private readonly IRelogio _relogio;
        private readonly TimeSpan _intervalo;
        private readonly TimeSpan _limiteDeReproducao;
        private readonly Timer _timer;
        private readonly CancellationTokenSource _desligamento = new CancellationTokenSource();

        // Protege so os campos abaixo. Nunca chamar outro servico com ela tomada: AplicarReset avisa a UI, que pode
        // estar esperando esta mesma trava em Pausar.
        private readonly object _trava = new object();
        private bool _iniciado;
        private bool _pausado;
        private bool _descartado;
        private DateTime _verificadoAte;
        private DateTime _pausadoAte;

        // Usados apenas dentro de Verificar, que nunca roda em paralelo.
        private readonly HashSet<Tuple<TipoBip, DateTime>> _tocados = new HashSet<Tuple<TipoBip, DateTime>>();
        private Type _ultimaFalha;
        private int _verificando;

        public AgendadorService(
            IGradeService gradeService,
            IConfiguracaoService configuracaoService,
            IAudioService audioService,
            IRegistroDeBips registro,
            IRelogio relogio)
            : this(
                gradeService,
                configuracaoService,
                audioService,
                registro,
                relogio,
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
            TimeSpan intervalo,
            TimeSpan limiteDeReproducao)
        {
            _gradeService = gradeService;
            _configuracaoService = configuracaoService;
            _audioService = audioService;
            _registro = registro;
            _relogio = relogio;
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
                _verificadoAte = ObterInstanteAnterior(_relogio.Agora);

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
            lock (_trava)
            {
                // Avanca antes de tocar: uma falha daqui em diante nao pode repetir o bip no proximo tick.
                _verificadoAte = agora;
                pausado = _pausado;
                pausadoAte = _pausadoAte;
            }

            if (saltoLongo)
            {
                _registro.RegistrarFalha(
                    "O PC ficou suspenso ou o relogio mudou por mais de 24 horas. "
                    + "Os bips anteriores as ultimas 24 horas nao tocaram e nao estao listados.");
            }

            List<Task> reproducoes = new List<Task>();
            foreach (Bip bip in bips)
            {
                string motivo = ObterMotivoDoDescarte(bip, agora, pausado || bip.Momento <= pausadoAte);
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

        private string ObterMotivoDoDescarte(Bip bip, DateTime agora, bool venceuNaPausa)
        {
            if (_tocados.Contains(Tuple.Create(bip.Tipo, bip.Momento)))
            {
                return "ja tinha tocado antes de o relogio do PC ser atrasado";
            }

            if (venceuNaPausa)
            {
                return "o PadelAlarm estava pausado";
            }

            return agora - bip.Momento > ToleranciaDeAtraso
                ? "passou da hora; o PC estava suspenso ou o relogio foi adiantado"
                : null;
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
                _registro.RegistrarFalha("A tela nao foi avisada do bip: " + falha.Message);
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

                    // Task.Run porque o audio pode bloquear antes do primeiro await, e isso atrasaria o relogio.
                    Task reproducao = Task.Run(
                        () => _audioService.TocarBipAsync(bip.Som, _configuracaoService.Atual.Audio, token));
                    Task primeira = await Task
                        .WhenAny(reproducao, Task.Delay(_limiteDeReproducao, _desligamento.Token))
                        .ConfigureAwait(false);

                    if (primeira != reproducao && !_desligamento.IsCancellationRequested)
                    {
                        cancelamento.Cancel();
                        throw new TimeoutException("o audio nao terminou dentro do limite de tempo");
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
                    "Nao tocou o " + DescricaoDeBip.Descrever(bip) + " (" + bip.Som + "): " + falha.Message);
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
