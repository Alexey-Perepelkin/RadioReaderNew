using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ReaderRadio.Devices
{
    /// <summary>
    /// Автоматический реестр драйверов радиостанций.
    /// Сканирует текущую сборку и создает экземпляры всех классов, реализующих IRadioReader.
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
