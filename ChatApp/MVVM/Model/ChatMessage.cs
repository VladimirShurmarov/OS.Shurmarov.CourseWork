using System;

namespace ChatClient.MVVM.Model
{
    public class ChatMessage
    {
        public string Username { get; set; }
        public string Text { get; set; }
        public DateTime Timestamp { get; set; }
        public bool IsOwnMessage { get; set; }
        public bool IsPrivate { get; set; }
        public string PrivateChatWith { get; set; }

        public string FormattedTime => Timestamp.ToString("HH:mm");

        public string DisplayUsername
        {
            get
            {
                if (IsPrivate)
                    return $" {Username}";
                return Username;
            }
        }
    }
}