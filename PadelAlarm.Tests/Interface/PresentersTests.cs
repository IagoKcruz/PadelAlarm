using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PadelAlarm.Desktop.Telas;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class PresentersTests
    {
        private const BindingFlags Tudo = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
            | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        /// <summary>Vale tambem para os que ainda vao ser criados: basta o nome terminar em Presenter ou View.</summary>
        [Fact]
        public void PresentersEInterfacesDeViewNaoConhecemOWinForms()
        {
            Type[] tipos = typeof(DialogoDeHorarioPresenter).Assembly.GetTypes()
                .Where(tipo => EhDoPadrao(tipo) || (tipo.DeclaringType != null && EhDoPadrao(tipo.DeclaringType)))
                .ToArray();

            Assert.Contains(typeof(DialogoDeHorarioPresenter), tipos);
            Assert.Contains(typeof(IDialogoDeHorarioView), tipos);
            Assert.Empty(tipos
                .SelectMany(tipo => ObterTiposUsados(tipo).Where(EhDeTela).Select(usado => tipo.Name + " usa " + usado.Name)));
        }

        private static bool EhDoPadrao(Type tipo)
        {
            return tipo.Name.EndsWith("Presenter", StringComparison.Ordinal)
                || (tipo.IsInterface && tipo.Name.EndsWith("View", StringComparison.Ordinal));
        }

        private static bool EhDeTela(Type tipo)
        {
            string espaco = tipo.Namespace ?? string.Empty;
            return espaco.StartsWith("System.Windows.Forms", StringComparison.Ordinal)
                || espaco.StartsWith("System.Drawing", StringComparison.Ordinal)
                || (tipo.BaseType != null && EhDeTela(tipo.BaseType));
        }

        /// <summary>Campos, parametros, retornos e variaveis. Chamada estatica dentro de um metodo nao aparece aqui.</summary>
        private static IEnumerable<Type> ObterTiposUsados(Type tipo)
        {
            IEnumerable<MethodBase> metodos = tipo.GetMethods(Tudo).Concat<MethodBase>(tipo.GetConstructors(Tudo));
            return tipo.GetFields(Tudo).Select(campo => campo.FieldType)
                .Concat(tipo.GetMethods(Tudo).Select(metodo => metodo.ReturnType))
                .Concat(metodos.SelectMany(metodo => metodo.GetParameters()).Select(parametro => parametro.ParameterType))
                .Concat(metodos.SelectMany(ObterVariaveis));
        }

        private static IEnumerable<Type> ObterVariaveis(MethodBase metodo)
        {
            return metodo.GetMethodBody()?.LocalVariables.Select(variavel => variavel.LocalType) ?? Type.EmptyTypes;
        }
    }
}
