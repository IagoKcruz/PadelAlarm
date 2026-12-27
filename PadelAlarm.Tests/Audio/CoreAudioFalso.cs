using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Infrastructure.Audio;

namespace PadelAlarm.Tests.Audio
{
    internal sealed class CoreAudioFalso : ICoreAudio
    {
        public const string Padrao = "p2";
        public const string Usb = "usb";

        public List<string> Ativos { get; } = new List<string> { Padrao, Usb };

        public Dictionary<string, List<SessaoFalsa>> Sessoes { get; } = new Dictionary<string, List<SessaoFalsa>>
        {
            { Padrao, new List<SessaoFalsa>() },
            { Usb, new List<SessaoFalsa>() }
        };

        public List<string> Maximizados { get; } = new List<string>();

        public Exception FalhaAoAbrirSessoes { get; set; }

        public Exception FalhaAoMaximizar { get; set; }

        public IReadOnlyList<DispositivoDeSaida> ListarDispositivos()
        {
            return Ativos.Select(id => new DispositivoDeSaida(id, id, id == Ativos[0])).ToList();
        }

        public string ResolverDispositivo(string dispositivoId)
        {
            return Ativos.Contains(dispositivoId) ? dispositivoId : Ativos.FirstOrDefault();
        }

        public IReadOnlyList<ISessaoDeAudio> AbrirSessoes(string dispositivoId, string nomeDoProcesso)
        {
            if (FalhaAoAbrirSessoes != null)
            {
                throw FalhaAoAbrirSessoes;
            }

            List<SessaoFalsa> sessoes = Sessoes[dispositivoId].ToList();
            sessoes.ForEach(sessao => sessao.Abertas++);
            return sessoes;
        }

        public void MaximizarSessaoDoApp(string dispositivoId)
        {
            if (FalhaAoMaximizar != null)
            {
                throw FalhaAoMaximizar;
            }

            Maximizados.Add(dispositivoId);
        }
    }
}
