using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>
    /// Os sons sao sempre nomes de arquivo dentro de CaminhosDoApp.PastaSons. Dispositivo null, ou que sumiu,
    /// significa o padrao do Windows. Pode ser chamado de qualquer thread.
    /// </summary>
    public interface IAudioService : IDisposable
    {
        IReadOnlyList<DispositivoDeSaida> ListarDispositivos();

        /// <summary>Nomes dos arquivos de som encontrados na pasta, para os seletores.</summary>
        IReadOnlyList<string> ListarSons();

        /// <summary>Volume da sessao do Chrome, de 0 a 100, ou null se o Chrome nao tiver sessao de audio.</summary>
        int? ObterVolumeDaMusica(string dispositivoMusicaId);

        /// <summary>Devolve false se o Chrome nao tiver sessao de audio; nesse caso nao ha o que ajustar.</summary>
        bool DefinirVolumeDaMusica(string dispositivoMusicaId, int volume);

        /// <summary>
        /// Toca o arquivo inteiro e so termina depois do fade in. Faz ducking apenas quando musica e bip saem pelo
        /// mesmo dispositivo, e ao final a musica volta para configuracao.VolumeMusica. Com
        /// VolumeConhecido falso, ela volta para o volume em que estava antes do bip, ou para um volume baixo e audivel se
        /// estava quase muda; esse valor nao e guardado. Chamadas simultaneas sao tocadas em sequencia. Lanca excecao se o
        /// som nao puder ser tocado, sempre restaurando a musica antes.
        /// </summary>
        Task TocarBipAsync(string som, ConfiguracaoDeAudio configuracao, CancellationToken cancellationToken);

        /// <summary>Botao "testar": mesmo comportamento do bip real.</summary>
        Task TestarSomAsync(string som, ConfiguracaoDeAudio configuracao, CancellationToken cancellationToken);
    }
}
