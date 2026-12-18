using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ReaderRadio.UI.Console.Interfaces;

namespace ReaderRadio.UI.Console
{
    /// <summary>
    /// Библиотека консольных модулей: автоматически находит все классы пунктов меню
    /// по интерфейсу IConsoleMenuModule и собирает их в отсортированный по HotKey список.
    /// </summary>
    public class ConsoleModuleRegistry
    {
        public IReadOnlyList<IConsoleMenuModule> Modules { get; }

        /// <param name="services">Общие сервисы приложения, автоматически подставляемые в конструкторы модулей.</param>
        public ConsoleModuleRegistry(params object[] services)
        {
            var iface = typeof(IConsoleMenuModule);
            Modules = Assembly.GetExecutingAssembly()
                .GetTypes()
                .Where(t => iface.IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
                .Select(t => CreateInstance(t, services))
                .OrderBy(m => m.HotKey)
                .ToList();
        }

        private static IConsoleMenuModule CreateInstance(Type type, object[] services)
        {
            var ctor = type.GetConstructors().OrderByDescending(c => c.GetParameters().Length).First();
            var args = ctor.GetParameters()
                .Select(p => services.FirstOrDefault(s => s != null && p.ParameterType.IsInstanceOfType(s)))
                .ToArray();
            return (IConsoleMenuModule)ctor.Invoke(args);
        }
    }
}
