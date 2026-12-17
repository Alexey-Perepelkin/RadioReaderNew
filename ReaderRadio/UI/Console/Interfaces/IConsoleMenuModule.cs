namespace ReaderRadio.UI.Console.Interfaces
{
    /// <summary>
    /// Единый интерфейс любого независимого раздела консольного меню.
    /// Позволяет подключать новые сервисы без изменения главного меню и соседних модулей.
    /// </summary>
    public interface IConsoleMenuModule
    {
        /// <summary>Горячая клавиша для запуска раздела (например, '1' или '2').</summary>
        char HotKey { get; }

        /// <summary>Название раздела в главном меню на русском языке.</summary>
        string Title { get; }

        /// <summary>Запускает интерактивный цикл работы конкретного раздела.</summary>
        void Run();
    }
}
