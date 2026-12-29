using System;
using System.Collections.Generic;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>
    /// Log em CaminhosDoApp.PastaLogs. Alteracao de configuracao nunca entra aqui. Uma falha ao gravar o log
    /// nao pode lancar excecao, para nao impedir o proximo bip.
    /// </summary>
    public interface IRegistroDeBips
    {
        void RegistrarBipTocado(Bip bip, DateTime tocadoEm);

        void RegistrarBipDescartado(Bip bip, string motivo);

        /// <summary>Problema tecnico: dispositivo de audio sumiu, config.json corrompido, som que nao tocou.</summary>
        void RegistrarFalha(string mensagem);

        /// <summary>Algo que deu certo e vale saber depois: migracao do config.json, pasta de dados em outro lugar.</summary>
        void RegistrarAviso(string mensagem);

        /// <summary>Linhas do dia, da mais antiga para a mais nova; vazio se nao houver registro.</summary>
        IReadOnlyList<string> LerDia(DateTime data);
    }
}
