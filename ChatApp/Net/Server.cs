using ChatClient.Net.IO;
using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;

namespace ChatClient.Net
{
    class Server
    {

        TcpClient _client;
        public PacketReader PacketReader;

        public event Action connectedEvent;
        public event Action msgReceivedEvent;
        public event Action userDisconnectEvent;
        public event Action privateMsgReceivedEvent;

        public Server()
        {
            _client = new TcpClient();
        }

        public void ConnectToServer(string username)
        {
            if(!_client.Connected)
            {
                _client.Connect("127.0.0.1",  7891);
                PacketReader = new PacketReader(_client.GetStream());

                if (!string.IsNullOrEmpty(username))
                {
                    var connectPacket = new PacketBuilder();
                    connectPacket.WriteOpCode(OpCode.Connect); // теперь коды операций заданы по конкретно
                    connectPacket.WriteMessage(username);
                    _client.Client.Send(connectPacket.GetPacketBytes()); // Обработка отправления пакетов серверу
                }
                ReadPackets();

                
            }
        }
        private void ReadPackets()
        {
            Task.Run(() => 
            { 
                while (true)
                {
                    var opcode = (OpCode)PacketReader.ReadByte();
                    switch (opcode)
                    {
                        case OpCode.Connected:
                            connectedEvent?.Invoke();
                            break;
                        case OpCode.Message:
                            msgReceivedEvent?.Invoke();
                            break;
                        case OpCode.PrivateMessage:
                            privateMsgReceivedEvent?.Invoke();
                            break;
                        case OpCode.Disconnect:
                            userDisconnectEvent?.Invoke();
                            break;

                        default:
                            Console.WriteLine("Вот так то");
                            break;


                    }
                }
            
            });
        }

        public void SendMessageToServer(string message)
        {
            var messagePacket = new PacketBuilder();
            messagePacket.WriteOpCode(OpCode.Message); // Задаем код операции отправления сообщения и затем отправляем его
            messagePacket.WriteMessage(message);
            _client.Client.Send(messagePacket.GetPacketBytes());

        }

        public void SendPrivateMessage(string targetUID, string message)
        {
            var privatePacket = new PacketBuilder();
            privatePacket.WriteOpCode(OpCode.PrivateMessage);
            privatePacket.WriteMessage(targetUID);
            privatePacket.WriteMessage(message);
            _client.Client.Send(privatePacket.GetPacketBytes());
        }
    }
}
