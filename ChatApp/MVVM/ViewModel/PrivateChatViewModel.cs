using ChatClient.MVVM.Model;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace ChatClient.MVVM.ViewModel
{
    public class PrivateChatViewModel
    {
        public string PartnerUID { get; set; }
        public string PartnerName { get; set; }
        public ObservableCollection<ChatMessage> Messages { get; set; }
        public string UnreadCount { get; set; }
        public DateTime LastMessageTime { get; set; }
        public string LastMessagePreview { get; set; }

        public PrivateChatViewModel(string partnerUID, string partnerName)
        {
            PartnerUID = partnerUID;
            PartnerName = partnerName;
            Messages = new ObservableCollection<ChatMessage>();
            UnreadCount = "0";
        }
    }
}
