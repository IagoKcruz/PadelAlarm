namespace PadelAlarm.Core.Application
{
    /// <summary>O que uma operacao em varias celulas alcancou e o que ficou de fora por estar com cadeado fechado.</summary>
    public sealed class ResultadoDoLote
    {
        public ResultadoDoLote(int alteradas, int travadas)
        {
            Alteradas = alteradas;
            Travadas = travadas;
        }

        /// <summary>Celulas do escopo sem cadeado fechado, mesmo as que ja estavam como pedido.</summary>
        public int Alteradas { get; }

        /// <summary>Celulas do escopo que ficaram como estavam.</summary>
        public int Travadas { get; }

        public bool TudoTravado
        {
            get { return Alteradas == 0 && Travadas > 0; }
        }
    }
}
