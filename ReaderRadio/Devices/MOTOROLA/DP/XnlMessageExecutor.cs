using System;
using Motorola.Common.Communication;
using Motorola.Common.Communication.CommunicationPipe;

namespace ReaderRadio.Devices.Mototrbo
{
    /// <summary>
    /// Связующее звено (адаптер) между менеджером чтения памяти (PcrCpsSequenceManager)
    /// и сетевым транспортом XNL (протокол общения с радиостанциями MOTOTRBO).
    /// Реализует стандартный интерфейс IMessageExecutor из библиотек Motorola CPS.
    /// </summary>
    internal sealed class XnlMessageExecutor : IMessageExecutor
    {
        // Экземпляр XNL-подключения, через который уходят и приходят пакеты по TCP (порт 8002)
        private readonly Xnl _xnl;

        // Время ожидания ответа от радиостанции по умолчанию (в миллисекундах)
        private int _timeout = 5000;

        /// <summary>
        /// Канал связи (TCP-труба), используемый для передачи данных.
        /// Требуется контрактом интерфейса IMessageExecutor.
        /// </summary>
        public ICommunicationPipe CommPipe { get; set; }

        /// <summary>
        /// Конструктор исполнителя сообщений.
        /// </summary>
        /// <param name="xnl">Активное XNL-соединение с радиостанцией.</param>
        /// <param name="pipe">Открытый TCP-канал связи (TcpClientCommPipe).</param>
        public XnlMessageExecutor(Xnl xnl, ICommunicationPipe pipe)
        {
            _xnl = xnl ?? throw new ArgumentNullException(nameof(xnl));
            CommPipe = pipe ?? throw new ArgumentNullException(nameof(pipe));
        }

        /// <summary>
        /// Инициализация перед началом обмена.
        /// Соединение XNL уже открыто в MototrboPortProtocol, поэтому здесь действий не требуется.
        /// </summary>
        public void Setup() { }

        /// <summary>
        /// Завершение сеанса обмена.
        /// Закрытие XNL и TCP-канала контролируется в блоке finally в MototrboPortProtocol.
        /// </summary>
        public void TearDown() { }

        /// <summary>
        /// Позволяет библиотеке Motorola динамически изменять таймаут ожидания ответа от рации.
        /// </summary>
        /// <param name="timeout">Новый таймаут в миллисекундах.</param>
        public void SetRxTimeoutTimer(int timeout)
        {
            if (timeout > 0)
                _timeout = timeout;
        }

        /// <summary>
        /// Главный метод обмена: собирает бинарный пакет из объекта команды,
        /// отправляет его в рацию по XNL и при необходимости расшифровывает ответ.
        /// </summary>
        /// <param name="msg">Команда чтения/записи от менеджера последовательности (PcrCpsSequenceManager).</param>
        public void SendAndReceiveMessage(IMessage msg)
        {
            if (msg == null) return;

            // 1. Формируем байтовый буфер команды и получаем фактическую длину пакета
            byte[] buffer = new byte[4096];
            int length = msg.BuildCommandMessage(buffer);

            // 2. Отправляем пакет в радиостанцию и получаем уникальный ID транзакции,
            //    чтобы потом сопоставить ответ именно с этим запросом
            ushort transactionId = _xnl.SendDataMessage(buffer, length);

            // 3. Если команда предполагает ответ от радиостанции — ждём и разбираем его
            if (msg.hasReply)
            {
                // Берём индивидуальный таймаут команды, если он задан, иначе — общий _timeout
                int waitMs = msg.ReadTimeout > 0 ? msg.ReadTimeout : _timeout;

                // Читаем ответный пакет по ID транзакции
                byte[] response = _xnl.ReceiveDataMessage(waitMs, transactionId);

                // Если ответ получен, передаём байты обратно в объект msg для расшифровки полей
                if (response != null && response.Length > 0)
                {
                    msg.DecodeReplyMessage(response, 0, response.Length);
                }
            }
        }

        /// <summary>
        /// Освобождение ресурсов (управляется снаружи в MototrboPortProtocol).
        /// </summary>
        public void Dispose() { }
    }
}
