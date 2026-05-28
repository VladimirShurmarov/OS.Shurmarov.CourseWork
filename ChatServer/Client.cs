using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using System.Threading.Tasks;
using System.Net.Sockets;
using ChatServer.Net.IO;
using ChatServer.Net;

namespace ChatServer
{
    class Client
    {
        public string Username { get; set; }
        public Guid UID{ get; set; }

        public TcpClient ClientSocket{ get; set; }

        PacketReader _packetReader;

        public Client(TcpClient client)
        {
            ClientSocket = client;
            UID = Guid.NewGuid();
            _packetReader = new PacketReader(ClientSocket.GetStream());

            var opcode = (OpCode)_packetReader.ReadByte();
            if (opcode == OpCode.Connect)
            {
                Username = _packetReader.ReadMessage();
            }


            Console.WriteLine($"[{DateTime.Now}]: Пользователь под именем {Username} подключился");

            Task.Run(() => Process());  // запускаем процесс обмена сообщениями

        }


        void Process()
        {
            while (true)
            {
                try
                {
                    var opcode = (OpCode)_packetReader.ReadByte();
                    switch (opcode)
                    {
                        case OpCode.Message:
                            var msg = _packetReader.ReadMessage();
                            Console.WriteLine($"[{DateTime.Now}]: Получено сообщение от {Username}: {msg}");
                            // Отправляем сообщение без форматирования
                            Program.BroadcastMessage(Username, msg);
                            break;
                        case OpCode.PrivateMessage:
                            var targetUID = _packetReader.ReadMessage();
                            var privateMsg = _packetReader.ReadMessage();
                            Console.WriteLine($"[{DateTime.Now}]: Личное сообщение от {Username} для {targetUID}: {privateMsg}");
                            var targetUser = Program._users.FirstOrDefault(x => x.UID.ToString() == targetUID);
                            if (targetUser == null)
                            {
                                targetUser = Program._users.FirstOrDefault(x => x.Username == targetUID);
                            }

                            if (targetUser != null)
                            {
                                Program.BroadcastPrivateMessage(Username, targetUser.UID.ToString(), privateMsg);
                            }
                            else
                            {
                                Console.WriteLine($"Не найден получатель: {targetUID}");
                            }
                            break;
                        default:
                            break;
                    }
                }
                catch (Exception)
                {
                    Console.WriteLine($"[{UID.ToString()}].[{Username}]: Отключился!");
                    Program.BroadcastDisconnect(UID.ToString());
                    ClientSocket.Close();
                    break;
                }
            }
        }
    }
}
