using System.Collections.Generic;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Infrastructure.Audio
{
    /// <summary>Isola o Windows, para os testes nao tocarem som nem mexerem no volume da maquina.</summary>
    internal interface ICoreAudio
    {
        IReadOnlyList<DispositivoDeSaida> ListarDispositivos();

        /// <summary>
        /// Devolve o id do dispositivo se ele estiver ativo; senao, ou com id null, o do padrao do Windows.
        /// Null se nao houver nenhuma saida.
        /// </summary>
        string ResolverDispositivo(string dispositivoId);

        /// <summary>Foto das sessoes vivas do processo no dispositivo. Quem chama libera cada uma.</summary>
        IReadOnlyList<ISessaoDeAudio> AbrirSessoes(string dispositivoId, string nomeDoProcesso);

        /// <summary>Poe a sessao do proprio app em 100% e sem mudo.</summary>
        void MaximizarSessaoDoApp(string dispositivoId);
    }
}
