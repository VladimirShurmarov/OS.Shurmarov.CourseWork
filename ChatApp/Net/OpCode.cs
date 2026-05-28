using System;
using System.Collections.Generic;
using System.Text;

namespace ChatClient.Net
{
    public enum OpCode : byte
    {
        Connect = 0,      // Подключение клиента к серверу
        Connected = 1,    // Оповещение о подключении нового пользователя
        Message = 5,      // Текстовое сообщение (общий чат)
        PrivateMessage = 6, // ЛИЧНОЕ СООБЩЕНИЕ
        Disconnect = 10   // Отключение пользователя
    }
}
