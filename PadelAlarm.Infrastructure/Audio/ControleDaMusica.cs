using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PadelAlarm.Core;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Infrastructure.Audio
{
    /// <summary>
    /// Unico dono do volume da sessao do Chrome: a barrinha e o ducking passam por aqui e nao disputam o fade.
    /// </summary>
    internal sealed class ControleDaMusica : IDisposable
    {
        public const string NomeDoProcesso = "chrome";

        public static readonly TimeSpan DuracaoFadeOut = TimeSpan.FromMilliseconds(400);
        public static readonly TimeSpan DuracaoFadeIn = TimeSpan.FromMilliseconds(1200);

        // Os mesmos valores com que a tela adota o volume do Chrome quando nao ha um gravado (VolumeSemConfiguracao).
        private const int QuaseMudo = 5;
        private const int VolumeSeguro = 30;

        private static readonly TimeSpan PassoDoFade = TimeSpan.FromMilliseconds(20);
        private static readonly TimeSpan IntervaloDoVolumePendente = TimeSpan.FromSeconds(5);

        private readonly ICoreAudio _coreAudio;
        private readonly ICronometro _cronometro;
        private readonly IRegistroDeBips _registro;
        private readonly Timer _temporizador;
        private readonly object _trava = new object();

        private string _dispositivoEmDucking;
        private int _volumeAlvo;
        private bool _haVolumePendente;
        private string _dispositivoPendente;
        private int _volumePendente;
        private bool _encerrado;
        private string _ultimaFalha;

        public ControleDaMusica(ICoreAudio coreAudio, ICronometro cronometro, IRegistroDeBips registro)
        {
            _coreAudio = coreAudio;
            _cronometro = cronometro;
            _registro = registro;
            _temporizador = new Timer(estado => AplicarVolumePendente(), null, Timeout.Infinite, Timeout.Infinite);
        }

        public int? ObterVolume(string dispositivoId)
        {
            lock (_trava)
            {
                try
                {
                    string dispositivo = _coreAudio.ResolverDispositivo(dispositivoId);
                    if (dispositivo == null)
                    {
                        return null;
                    }

                    // Durante o bip a sessao esta em 0; a tela nao pode ler esse valor e grava-lo como preferencia.
                    if (dispositivo == _dispositivoEmDucking)
                    {
                        return _volumeAlvo;
                    }

                    return LerVolume(dispositivo);
                }
                catch (Exception excecao)
                {
                    RegistrarFalha(Modelo.Preencher(Mensagens.FalhaAoLerVolumeDaMusica, excecao.Message));
                    return null;
                }
            }
        }

        /// <summary>
        /// Para onde a musica volta depois do bip quando nao ha volume gravado: o que ela tem agora. Null se nao ha musica.
        /// </summary>
        public int? ObterVolumeDeRetorno(string dispositivoId)
        {
            lock (_trava)
            {
                // Chrome fechado durante o bip anterior reabre em 0: o volume certo e o que ainda espera por ele.
                if (_haVolumePendente)
                {
                    return _volumePendente;
                }

                // Mudo assim, foi um bip interrompido por queda do app ou do PC. Devolver esse valor o manteria mudo.
                int? volume = ObterVolume(dispositivoId);
                return volume <= QuaseMudo ? VolumeSeguro : volume;
            }
        }

        public bool DefinirVolume(string dispositivoId, int volume)
        {
            lock (_trava)
            {
                try
                {
                    string dispositivo = _coreAudio.ResolverDispositivo(dispositivoId);
                    if (dispositivo != null && dispositivo == _dispositivoEmDucking)
                    {
                        _volumeAlvo = volume;
                        return true;
                    }

                    if (dispositivo != null && AplicarEmTodas(dispositivo, volume))
                    {
                        CancelarPendente();
                        return true;
                    }
                }
                catch (Exception excecao)
                {
                    RegistrarFalha(Modelo.Preencher(Mensagens.FalhaAoAjustarVolumeDaMusica, excecao.Message));
                }

                AgendarPendente(dispositivoId, volume);
                return false;
            }
        }

        /// <summary>Fade out. Sem sessao do Chrome, so deixa o volume pendente. So lanca excecao em cancelamento.</summary>
        public async Task AbaixarAsync(string dispositivo, int volumeDeRetorno, CancellationToken cancellationToken)
        {
            lock (_trava)
            {
                _dispositivoEmDucking = dispositivo;
                _volumeAlvo = volumeDeRetorno;
            }

            try
            {
                bool haMusica = await FazerFadeAsync(dispositivo, () => 0, DuracaoFadeOut, cancellationToken)
                    .ConfigureAwait(false);
                if (!haMusica)
                {
                    lock (_trava)
                    {
                        _dispositivoEmDucking = null;
                        AgendarPendente(dispositivo, _volumeAlvo);
                    }
                }
            }
            catch (Exception excecao) when (!(excecao is OperationCanceledException))
            {
                RegistrarFalha(Modelo.Preencher(Mensagens.FalhaAoAbaixarMusica, excecao.Message));
            }
        }

        /// <summary>Fade in ate o volume configurado. Nunca lanca excecao; cancelar so pula o fade.</summary>
        public async Task RestaurarAsync(CancellationToken cancellationToken)
        {
            string dispositivo;
            lock (_trava)
            {
                dispositivo = _dispositivoEmDucking;
            }

            if (dispositivo == null)
            {
                return;
            }

            try
            {
                await FazerFadeAsync(dispositivo, () => _volumeAlvo, DuracaoFadeIn, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // O volume final e aplicado abaixo de qualquer jeito.
            }
            catch (Exception excecao)
            {
                RegistrarFalha(Modelo.Preencher(Mensagens.FalhaAoVoltarMusica, excecao.Message));
            }

            lock (_trava)
            {
                _dispositivoEmDucking = null;
                DefinirVolume(dispositivo, _volumeAlvo);
            }
        }

        /// <summary>
        /// O Windows guarda o volume da sessao: se o Chrome fechar durante o bip, reabre em 0. Por isso o volume que
        /// nao encontrou sessao fica pendente ate ela aparecer.
        /// </summary>
        internal void AplicarVolumePendente()
        {
            lock (_trava)
            {
                if (!_haVolumePendente || _encerrado)
                {
                    return;
                }

                if (_dispositivoEmDucking == null)
                {
                    DefinirVolume(_dispositivoPendente, _volumePendente);
                }
                else
                {
                    AgendarPendente(_dispositivoPendente, _volumePendente);
                }
            }
        }

        public void Dispose()
        {
            lock (_trava)
            {
                _encerrado = true;
                _temporizador.Dispose();
            }
        }

        private async Task<bool> FazerFadeAsync(
            string dispositivo,
            Func<int> obterDestino,
            TimeSpan duracao,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<ISessaoDeAudio> sessoes = _coreAudio.AbrirSessoes(dispositivo, NomeDoProcesso);
            try
            {
                if (sessoes.Count == 0)
                {
                    return false;
                }

                float[] partidas = new float[sessoes.Count];
                for (int indice = 0; indice < sessoes.Count; indice++)
                {
                    partidas[indice] = LerDe(sessoes[indice]) ?? 0;
                }

                TimeSpan inicio = _cronometro.Decorrido;
                double progresso = 0;
                while (progresso < 1)
                {
                    await _cronometro.EsperarAsync(PassoDoFade, cancellationToken).ConfigureAwait(false);

                    // Pelo tempo real, e nao por contagem de passos: a espera do Windows atrasa ate 15 ms por passo.
                    double decorrido = (_cronometro.Decorrido - inicio).TotalMilliseconds;
                    progresso = Math.Min(1, decorrido / duracao.TotalMilliseconds);
                    lock (_trava)
                    {
                        float destino = ParaEscalar(obterDestino());
                        for (int indice = 0; indice < sessoes.Count; indice++)
                        {
                            float volume = partidas[indice] + ((destino - partidas[indice]) * (float)progresso);
                            AplicarEm(sessoes[indice], volume);
                        }
                    }
                }

                return true;
            }
            finally
            {
                Liberar(sessoes);
            }
        }

        private int? LerVolume(string dispositivo)
        {
            IReadOnlyList<ISessaoDeAudio> sessoes = _coreAudio.AbrirSessoes(dispositivo, NomeDoProcesso);
            try
            {
                float? maior = null;
                foreach (ISessaoDeAudio sessao in sessoes)
                {
                    float? volume = LerDe(sessao);
                    if (volume.HasValue)
                    {
                        maior = Math.Max(maior ?? 0, volume.Value);
                    }
                }

                return maior.HasValue
                    ? (int?)Math.Round(maior.Value * ConfiguracaoDeAudio.VolumeMaximo)
                    : null;
            }
            finally
            {
                Liberar(sessoes);
            }
        }

        private bool AplicarEmTodas(string dispositivo, int volume)
        {
            IReadOnlyList<ISessaoDeAudio> sessoes = _coreAudio.AbrirSessoes(dispositivo, NomeDoProcesso);
            try
            {
                bool aplicou = false;
                foreach (ISessaoDeAudio sessao in sessoes)
                {
                    aplicou |= AplicarEm(sessao, ParaEscalar(volume));
                }

                return aplicou;
            }
            finally
            {
                Liberar(sessoes);
            }
        }

        private float? LerDe(ISessaoDeAudio sessao)
        {
            try
            {
                return sessao.Volume;
            }
            catch (Exception excecao)
            {
                RegistrarFalha(Modelo.Preencher(Mensagens.FalhaAoLerSessaoDoChrome, excecao.Message));
                return null;
            }
        }

        private bool AplicarEm(ISessaoDeAudio sessao, float volume)
        {
            try
            {
                sessao.Volume = volume;
                return true;
            }
            catch (Exception excecao)
            {
                // Uma sessao que morreu nao pode impedir o ajuste das outras.
                RegistrarFalha(Modelo.Preencher(Mensagens.FalhaAoAjustarSessaoDoChrome, excecao.Message));
                return false;
            }
        }

        private void AgendarPendente(string dispositivoId, int volume)
        {
            if (_encerrado)
            {
                return;
            }

            _haVolumePendente = true;
            _dispositivoPendente = dispositivoId;
            _volumePendente = volume;
            _temporizador.Change(IntervaloDoVolumePendente, Timeout.InfiniteTimeSpan);
        }

        private void CancelarPendente()
        {
            _haVolumePendente = false;
            if (!_encerrado)
            {
                _temporizador.Change(Timeout.Infinite, Timeout.Infinite);
            }
        }

        /// <summary>Nao repete a mesma mensagem em sequencia: o fade e o volume pendente encheriam o log.</summary>
        private void RegistrarFalha(string mensagem)
        {
            lock (_trava)
            {
                if (mensagem == _ultimaFalha)
                {
                    return;
                }

                _ultimaFalha = mensagem;
            }

            _registro.RegistrarFalha(mensagem);
        }

        private static float ParaEscalar(int volume)
        {
            return volume / (float)ConfiguracaoDeAudio.VolumeMaximo;
        }

        private static void Liberar(IReadOnlyList<ISessaoDeAudio> sessoes)
        {
            foreach (ISessaoDeAudio sessao in sessoes)
            {
                sessao.Dispose();
            }
        }
    }
}
