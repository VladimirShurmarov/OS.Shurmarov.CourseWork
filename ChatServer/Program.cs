using ChatServer.Net.IO;
using ChatServer.Net;
using System;
using System.Net;
using System.Net.Sockets;

namespace ChatServer
{
    class Program
    {
        static public List<Client> _users;
        static TcpListener _listener;

        static void Main(string[] args)
        {
            _users = new List<Client>();
            _listener = new TcpListener(IPAddress.Parse("127.0.0.1"), 7891);
            _listener.Start();

            while (true)
            {
                var client = new Client(_listener.AcceptTcpClient());
                _users.Add(client);
                BroadcastConnection();
            }
        }

        static void BroadcastConnection()
        {
            foreach (var user in _users)
            {
                foreach (var usr in _users)
                {
                    var broadcastPacket = new PacketBuilder();
                    broadcastPacket.WriteOpCode(OpCode.Connected);
                    broadcastPacket.WriteMessage(usr.Username);
                    broadcastPacket.WriteMessage(usr.UID.ToString());
                    user.ClientSocket.Client.Send(broadcastPacket.GetPacketBytes());
                }
            }
        }

        public static void BroadcastMessage(string fromUsername, string message)
        {
            foreach (var user in _users)
            {
                if (user.Username == fromUsername)
                    continue;

                var msgPacket = new PacketBuilder();
                msgPacket.WriteOpCode(OpCode.Message);
                msgPacket.WriteMessage(message);
                msgPacket.WriteMessage(fromUsername);
                user.ClientSocket.Client.Send(msgPacket.GetPacketBytes());
            }
        }

        public static void BroadcastDisconnect(string uid)
        {
            var disconnectedUser = _users.Where(x => x.UID.ToString() == uid).FirstOrDefault();
            _users.Remove(disconnectedUser);

            foreach (var user in _users)
            {
                var broadcastPacket = new PacketBuilder();
                broadcastPacket.WriteOpCode(OpCode.Disconnect);
                broadcastPacket.WriteMessage(uid);
                user.ClientSocket.Client.Send(broadcastPacket.GetPacketBytes());
            }
        }
        public static void BroadcastPrivateMessage(string fromUsername, string toUID, string message)
        {
            var targetUser = _users.FirstOrDefault(x => x.UID.ToString() == toUID);
            var fromUser = _users.FirstOrDefault(x => x.Username == fromUsername);

            if (targetUser != null)
            {
                // Отправляем получателю
                var privatePacketToTarget = new PacketBuilder();
                privatePacketToTarget.WriteOpCode(OpCode.PrivateMessage);
                privatePacketToTarget.WriteMessage(fromUsername); // от кого
                privatePacketToTarget.WriteMessage(message);       // сообщение
                targetUser.ClientSocket.Client.Send(privatePacketToTarget.GetPacketBytes());

                // Отправляем обратно отправителю (чтобы он увидел своё сообщение)
                if (fromUser != null && fromUser.UID != targetUser.UID)
                {
                    var privatePacketToSender = new PacketBuilder();
                    privatePacketToSender.WriteOpCode(OpCode.PrivateMessage);
                    privatePacketToSender.WriteMessage(fromUsername); // от кого (своё имя)
                    privatePacketToSender.WriteMessage(message);       // сообщение
                    fromUser.ClientSocket.Client.Send(privatePacketToSender.GetPacketBytes());
                }
            }
        }
    }
}