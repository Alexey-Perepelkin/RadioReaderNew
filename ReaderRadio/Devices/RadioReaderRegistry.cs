using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ReaderRadio.Devices
{
    /// <summary>
    /// Назначение: Автоматический реестр драйверов радиостанций.
    /// Откуда берёт данные: Сканирует текущую сборку через Reflection и находит все неабстрактные классы, реализующие IRadioReader.
    /// Куда передаёт данные: Возвращает отсортированный список экземпляров IRadioReader в точку входа Program.cs, сервисы и UI.
    /// </summary>
    public static class RadioReaderRegistry
    {
        public static List<IRadioReader> DiscoverAll()
        {
            var readerInterface = typeof(IRadioReader);

            return Assembly.GetExecutingAssembly()
                .GetTypes()
                .Where(t => readerInterface.IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
                .Select(t => (IRadioReader)Activator.CreateInstance(t))
                .OrderBy(r => r.ReaderName)
                .ToList();
        }
    }
}
