using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using System.Threading.Tasks;

namespace PadelAlarm.Medidor
{
    /// <summary>
    /// Implementa qualquer interface em tempo de execucao. O que nao tiver resposta definida devolve o valor vazio, entao
    /// um metodo novo na interface nao quebra o medidor.
    /// </summary>
    internal sealed class Duble : RealProxy
    {
        private readonly Dictionary<string, Func<object[], object>> _respostas;

        private Duble(Type tipo, Dictionary<string, Func<object[], object>> respostas)
            : base(tipo)
        {
            _respostas = respostas;
        }

        public static object Criar(Type tipo, Dictionary<string, Func<object[], object>> respostas = null)
        {
            return new Duble(tipo, respostas ?? new Dictionary<string, Func<object[], object>>()).GetTransparentProxy();
        }

        public override IMessage Invoke(IMessage msg)
        {
            IMethodCallMessage chamada = (IMethodCallMessage)msg;
            Type retorno = ((MethodInfo)chamada.MethodBase).ReturnType;
            object valor;
            if (_respostas.TryGetValue(chamada.MethodName, out Func<object[], object> resposta))
            {
                valor = resposta(chamada.InArgs);
            }
            else if (chamada.MethodName == "GetHashCode")
            {
                valor = 1;
            }
            else if (retorno == typeof(Task))
            {
                valor = Task.CompletedTask;
            }
            else
            {
                valor = retorno.IsValueType && retorno != typeof(void) ? Activator.CreateInstance(retorno) : null;
            }

            return new ReturnMessage(valor, null, 0, chamada.LogicalCallContext, chamada);
        }
    }
}
