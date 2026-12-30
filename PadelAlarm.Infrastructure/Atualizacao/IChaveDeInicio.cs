namespace PadelAlarm.Infrastructure.Atualizacao
{
    /// <summary>
    /// O valor que faz o Windows abrir o programa sozinho, criado pelo "Iniciar com o Windows.cmd". Os dois metodos
    /// podem lancar.
    /// </summary>
    public interface IChaveDeInicio
    {
        /// <summary>Nulo se o inicio automatico esta desligado; vazio se o valor existe mas nao e um texto.</summary>
        string Ler();

        void Gravar(string valor);
    }
}
