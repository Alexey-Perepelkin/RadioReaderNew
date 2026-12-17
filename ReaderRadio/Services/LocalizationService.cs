using System;
using System.Collections.Generic;

namespace ReaderRadio.Services
{
    /// <summary>
    /// Единый сервис локализации интерфейса (RU / EN) на основе settings.json.
    /// </summary>
    public class LocalizationService
    {
        public bool IsRussian { get; }

        // Все фразы интерфейса приложения
        private static readonly Dictionary<string, (string Ru, string En)> Messages =
            new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase)
            {
                ["AppTitle"] = ("ReaderRadio — Учет и чтение радиостанций", "ReaderRadio — Radio Accounting & Reading"),
                ["MainMenuHeader"] = ("READERRADIO — ГЛАВНОЕ МЕНЮ", "READERRADIO — MAIN MENU"),
                ["SelectMode"] = ("Выберите режим работы:", "Select operation mode:"),
                ["ExitApp"] = ("Выход из программы", "Exit application"),

                // Модуль работы с портами
                ["PortModuleTitle"] = ("Считывание радиостанций и запись серийных номеров (Порты)", "Read radios and write serial numbers (Ports)"),
                ["PortHeader"] = ("РАБОТА С ПОРТАМИ И РАДИОСТАНЦИЯМИ", "PORTS & RADIO STATIONS"),
                ["NoEndpoints"] = ("[ВНИМАНИЕ] Не найдено подключенных программаторов или USB-раций.", "[WARNING] No programmers or USB radios found."),
                ["ConnectCable"] = ("Подключите кабель и нажмите [R] для обновления.", "Connect the cable and press [R] to refresh."),
                ["AvailablePorts"] = ("Доступные подключения (нажмите цифру для старта):", "Available connections (press a number to start):"),
                ["RefreshPorts"] = ("Обновить список подключений", "Refresh connection list"),
                ["BackToMain"] = ("Вернуться в главное меню", "Return to main menu"),
                ["InterfaceLabel"] = ("Интерфейс:", "Interface:"),
                ["ReadingRadio"] = ("Определение модели радиостанции и чтение данных...", "Detecting radio model and reading data..."),
                ["UnknownSerialWarn"] = ("[!] У радиостанции не задан серийный номер (Unknown).", "[!] Radio serial number is not set (Unknown)."),
                ["ActionsWithSerial"] = ("Действия: [S] — Записать серийный номер | [Enter] — Следующая рация | [Esc] — В главное меню",
                                      "Actions: [S] — Write serial number | [Enter] — Next radio | [Esc] — Main menu"),
                ["ActionsNoSerial"] = ("Действия: [Enter] — Считать следующую рацию | [Esc] — В главное меню",
                                      "Actions: [Enter] — Read next radio | [Esc] — Main menu"),
                ["EnterNewSerial"] = ("Введите новый серийный номер (до 7 символов, Enter для отмены): ",
                                      "Enter new serial number (up to 7 chars, Enter to cancel): "),
                ["WriteCancelled"] = ("Запись отменена.", "Write cancelled."),
                ["WritingSerial"] = ("Запись серийного номера '{0}' на {1}...", "Writing serial number '{0}' to {1}..."),
                ["WriteSuccess"] = ("Серийный номер успешно прошит! Контрольное перечитывание...", "Serial number written! Verifying..."),
                ["WriteError"] = ("[ОШИБКА ЗАПИСИ]: {0}", "[WRITE ERROR]: {0}"),
                ["StatusSuccess"] = ("СТАТУС:         УСПЕШНО СЧИТАНО", "STATUS:         READ SUCCESS"),
                ["StatusError"] = ("СТАТУС:  ОШИБКА ЧТЕНИЯ", "STATUS:  READ ERROR"),
                ["ModelLabel"] = ("МОДЕЛЬ:         {0}", "MODEL:          {0}"),
                ["SerialLabel"] = ("СЕРИЙНЫЙ НОМЕР: {0}", "SERIAL NUMBER:  {0}"),
                ["ChannelsLabel"] = ("КАНАЛОВ:        {0}", "CHANNELS:       {0}"),
                ["ReasonLabel"] = ("ПРИЧИНА: {0}", "REASON:  {0}"),
                ["NoResponse"] = ("Радиостанция не ответила.", "Radio did not respond."),

                // Модуль базы данных
                ["DbModuleTitle"] = ("Просмотр таблиц и справочников базы данных", "View database tables and dictionaries"),
                ["EnterTableNum"] = ("Введите номер таблицы: ", "Enter table number: "),
                ["PressAnyKeyBack"] = ("Нажмите любую клавишу для возврата к списку таблиц...", "Press any key to return to the table list...")
            };

        public LocalizationService(SettingsService settings)
        {
            // Поддерживаем оба ключа ("Language" или "TableLanguage"), по умолчанию "ru"
            string lang = settings.Get("Language", settings.Get("TableLanguage", "ru"));
            IsRussian = !string.Equals(lang, "en", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Возвращает фразу на выбранном языке (с поддержкой подстановки {0}, {1}...).</summary>
        public string T(string key, params object[] args)
        {
            if (!Messages.TryGetValue(key, out var pair))
                return key;

            string text = IsRussian ? pair.Ru : pair.En;
            return args != null && args.Length > 0 ? string.Format(text, args) : text;
        }
    }
}
