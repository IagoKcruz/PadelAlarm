using System;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    public sealed class ConfiguracaoService : IConfiguracaoService
    {
        private readonly IConfiguracaoRepository _repository;
        private readonly object _trava = new object();
        private ConfiguracaoDoApp _atual;

        public ConfiguracaoService(IConfiguracaoRepository repository)
        {
            _repository = repository;
        }

        public event EventHandler ConfiguracaoAlterada;

        public ConfiguracaoDoApp Atual
        {
            get
            {
                lock (_trava)
                {
                    return ObterOuCarregar();
                }
            }
        }

        public string AvisoDeLeitura
        {
            get
            {
                lock (_trava)
                {
                    ObterOuCarregar();
                    return _repository.AvisoDeLeitura;
                }
            }
        }

        public bool ArquivoProtegido
        {
            get
            {
                lock (_trava)
                {
                    ObterOuCarregar();
                    return _repository.ArquivoProtegido;
                }
            }
        }

        public void ManterVolumeEmMemoria(int volume)
        {
            lock (_trava)
            {
                ConfiguracaoDoApp atual = ObterOuCarregar();
                _atual = atual.ComAudio(new ConfiguracaoDeAudio(
                    volume, atual.Audio.DispositivoMusicaId, atual.Audio.DispositivoBipId));
            }
        }

        public void Alterar(Func<ConfiguracaoDoApp, ConfiguracaoDoApp> alteracao)
        {
            lock (_trava)
            {
                ConfiguracaoDoApp anterior = ObterOuCarregar();
                ConfiguracaoDoApp nova = alteracao(anterior);
                if (ReferenceEquals(anterior, nova))
                {
                    return;
                }

                _repository.Salvar(nova);
                _atual = nova;
            }

            // Fora da trava: um assinante que use Invoke para a UI travaria se a UI estivesse esperando esta mesma trava.
            ConfiguracaoAlterada?.Invoke(this, EventArgs.Empty);
        }

        private ConfiguracaoDoApp ObterOuCarregar()
        {
            if (_atual == null)
            {
                _atual = _repository.Carregar();
            }

            return _atual;
        }
    }
}
