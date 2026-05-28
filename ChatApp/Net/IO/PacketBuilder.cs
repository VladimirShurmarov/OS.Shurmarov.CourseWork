using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ChatClient.Net.IO
{
    class PacketBuilder // Для отправки как строки
    {
        MemoryStream _ms;
        public PacketBuilder()
        {
            _ms = new MemoryStream();
        }

        public void WriteOpCode(OpCode opcode)
        {
            _ms.WriteByte((byte)opcode);
        }

        public void WriteMessage(string msg)
        {
            byte[] msgBytes = Encoding.UTF8.GetBytes(msg);  // получаем байты
            var msgLength = msgBytes.Length;                // длина в байтах
            _ms.Write(BitConverter.GetBytes(msgLength));
            _ms.Write(msgBytes);
        }

        public byte[] GetPacketBytes()
        {
            return _ms.ToArray();
        }
    }
}
