using System;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>Dono do estado em memoria. Seguro para uso por varias threads.</summary>
    public interface IConfiguracaoService
    {
        /// <summary>Disparado depois de gravar, na thread de quem alterou.</summary>
        event EventHandler ConfiguracaoAlterada;

        ConfiguracaoDoApp Atual { get; }

        /// <summary>Ver IConfiguracaoRepository.AvisoDeLeitura.</summary>
        string AvisoDeLeitura { get; }

        /// <summary>Ver IConfiguracaoRepository.ArquivoProtegido.</summary>
        bool ArquivoProtegido { get; }

        /// <summary>
        /// Aplica a alteracao e grava na hora. Se a alteracao ou a gravacao lancar excecao, o estado anterior e mantido.
        /// Devolver a mesma instancia significa que nada mudou: nao grava nem dispara o evento.
        /// </summary>
        void Alterar(Func<ConfiguracaoDoApp, ConfiguracaoDoApp> alteracao);

        /// <summary>
        /// Para a barrinha funcionar com o arquivo protegido: vale ate o programa fechar, sem gravar nem disparar o evento.
        /// </summary>
        void ManterVolumeEmMemoria(int volume);
    }
}
