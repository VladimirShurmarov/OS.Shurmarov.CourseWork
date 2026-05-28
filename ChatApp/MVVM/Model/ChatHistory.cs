using ChatApp;
using System;
using System.Collections.Generic;

namespace ChatClient.MVVM.Model
{
    public static class ChatHistory
    {
        // Старый класс теперь использует базу данных
        public static void SavePrivateMessage(string fromUser, string toUser, string message, bool isOwn)
        {
            DatabaseService.Instance.SavePrivateMessage(fromUser, toUser, message, isOwn);
        }

        public static List<ChatMessage> LoadPrivateHistory(string currentUser, string otherUser)
        {
            return DatabaseService.Instance.LoadPrivateHistory(currentUser, otherUser);
        }

        public static void SaveMessage(string username, string message, bool isOwnMessage)
        {
            DatabaseService.Instance.SavePublicMessage(username, message, isOwnMessage);
        }

        //public static List<ChatMessage> LoadTodayHistory()
        //{
        //    return DatabaseService.Instance.LoadTodayPublicHistory(App.Current?.MainWindow?.DataContext as dynamic?.Username);
        //}

        //// Вспомогательный метод для получения текущего пользователя
        //private static string GetCurrentUsername()
        //{
        //    // Можно сохранять в статическую переменную при подключении
        //    return ChatClient.Properties.Settings.Default.Username;
        //}
    }
}