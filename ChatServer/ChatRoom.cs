using System;
using System.Collections.Generic;
using System.Text;

namespace ChatServer
{
    public class ChatRoom
    {
        public string RoomId { get; set; }
        public string RoomName { get; set; }
        public ChatRoomType RoomType { get; set; }
        public List<string> Participants { get; set; } // UID участников
        public List<PrivateMessage> MessageHistory { get; set; }

        public ChatRoom(string roomId, string roomName, ChatRoomType type, params string[] participants)
        {
            RoomId = roomId;
            RoomName = roomName;
            RoomType = type;
            Participants = participants.ToList();
            MessageHistory = new List<PrivateMessage>();
        }
    }

    public enum ChatRoomType
    {
        Private = 0,  // Личный чат (1-on-1)
        Group = 1     // Групповой чат 
    }

    public class PrivateMessage
    {
        public string MessageId { get; set; }
        public string RoomId { get; set; }
        public string SenderUID { get; set; }
        public string SenderName { get; set; }
        public string Message { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
