using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace ChatClient.MVVM.Model
{
    public class DatabaseService
    {
        private readonly string _connectionString;
        private static DatabaseService _instance;

        public static DatabaseService Instance
        {
            get
            {
                if (_instance == null)
                {
                    string dbPath = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                        "ChatApp",
                        "ChatDatabase.db");

                    // Создаем папку, если её нет
                    string directory = Path.GetDirectoryName(dbPath);
                    if (!Directory.Exists(directory))
                        Directory.CreateDirectory(directory);

                    _instance = new DatabaseService(dbPath);
                }
                return _instance;
            }
        }

        private DatabaseService(string dbPath)
        {
            _connectionString = $"Data Source={dbPath}";
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            // Таблица для общего чата
            string createPublicMessagesTable = @"
                CREATE TABLE IF NOT EXISTS PublicMessages (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Username TEXT NOT NULL,
                    Message TEXT NOT NULL,
                    Timestamp TEXT NOT NULL,
                    IsOwnMessage INTEGER NOT NULL
                )";

            // Таблица для приватных сообщений
            string createPrivateMessagesTable = @"
                CREATE TABLE IF NOT EXISTS PrivateMessages (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    FromUser TEXT NOT NULL,
                    ToUser TEXT NOT NULL,
                    Message TEXT NOT NULL,
                    Timestamp TEXT NOT NULL,
                    IsOwnMessage INTEGER NOT NULL,
                    ConversationId TEXT NOT NULL
                )";

            // Индексы для быстрого поиска
            string createPublicIndex = @"
                CREATE INDEX IF NOT EXISTS idx_public_timestamp 
                ON PublicMessages(Timestamp)";

            string createPrivateIndex = @"
                CREATE INDEX IF NOT EXISTS idx_private_conversation 
                ON PrivateMessages(ConversationId, Timestamp)";

            using var command = new SqliteCommand(createPublicMessagesTable, connection);
            command.ExecuteNonQuery();

            command.CommandText = createPrivateMessagesTable;
            command.ExecuteNonQuery();

            command.CommandText = createPublicIndex;
            command.ExecuteNonQuery();

            command.CommandText = createPrivateIndex;
            command.ExecuteNonQuery();
        }

        // Сохранение сообщения общего чата
        public void SavePublicMessage(string username, string message, bool isOwnMessage)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            string sql = @"
                INSERT INTO PublicMessages (Username, Message, Timestamp, IsOwnMessage)
                VALUES (@username, @message, @timestamp, @isOwnMessage)";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@username", username);
            command.Parameters.AddWithValue("@message", message);
            command.Parameters.AddWithValue("@timestamp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            command.Parameters.AddWithValue("@isOwnMessage", isOwnMessage ? 1 : 0);

            command.ExecuteNonQuery();
        }

        // Загрузка истории общего чата за сегодня
        public List<ChatMessage> LoadTodayPublicHistory(string currentUsername)
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            return LoadPublicHistoryForDate(today, currentUsername);
        }

        // Загрузка истории общего чата за конкретную дату
        public List<ChatMessage> LoadPublicHistoryForDate(string date, string currentUsername)
        {
            var messages = new List<ChatMessage>();

            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            string sql = @"
                SELECT Username, Message, Timestamp, IsOwnMessage
                FROM PublicMessages
                WHERE DATE(Timestamp) = @date
                ORDER BY Timestamp ASC";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@date", date);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                string username = reader.GetString(0);

                var message = new ChatMessage
                {
                    Username = username,
                    Text = reader.GetString(1),
                    Timestamp = DateTime.Parse(reader.GetString(2)),
                    // КЛЮЧЕВОЕ ИЗМЕНЕНИЕ: вычисляем IsOwnMessage на основе текущего пользователя
                    IsOwnMessage = (username == currentUsername),
                    IsPrivate = false
                };
                messages.Add(message);
            }

            return messages;
        }

        // Сохранение приватного сообщения
        public void SavePrivateMessage(string fromUser, string toUser, string message, bool isOwnMessage)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            string conversationId = string.Compare(fromUser, toUser) < 0
                ? $"{fromUser}_{toUser}"
                : $"{toUser}_{fromUser}";

            string sql = @"
                INSERT INTO PrivateMessages (FromUser, ToUser, Message, Timestamp, IsOwnMessage, ConversationId)
                VALUES (@fromUser, @toUser, @message, @timestamp, @isOwnMessage, @conversationId)";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@fromUser", fromUser);
            command.Parameters.AddWithValue("@toUser", toUser);
            command.Parameters.AddWithValue("@message", message);
            command.Parameters.AddWithValue("@timestamp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            command.Parameters.AddWithValue("@isOwnMessage", isOwnMessage ? 1 : 0);
            command.Parameters.AddWithValue("@conversationId", conversationId);

            command.ExecuteNonQuery();
        }

        // Загрузка истории приватного чата
        public List<ChatMessage> LoadPrivateHistory(string currentUser, string otherUser)
        {
            var messages = new List<ChatMessage>();

            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            string conversationId = string.Compare(currentUser, otherUser) < 0
                ? $"{currentUser}_{otherUser}"
                : $"{otherUser}_{currentUser}";

            string sql = @"
                SELECT FromUser, ToUser, Message, Timestamp, IsOwnMessage
                FROM PrivateMessages
                WHERE ConversationId = @conversationId
                ORDER BY Timestamp ASC";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@conversationId", conversationId);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                string fromUser = reader.GetString(0);
                string toUser = reader.GetString(1);

                bool isOwn = (fromUser == currentUser);

                var message = new ChatMessage
                {
                    Username = fromUser,
                    Text = reader.GetString(2),
                    Timestamp = DateTime.Parse(reader.GetString(3)),
                    IsOwnMessage = isOwn,  // <-- ИСПРАВЛЕНО: вычисляем на основе текущего пользователя
                    IsPrivate = true,
                    PrivateChatWith = (fromUser == currentUser) ? toUser : fromUser
                };
                messages.Add(message);
            }

            return messages;
        }

        // Получение списка всех диалогов для пользователя
        public List<string> GetUserConversations(string username)
        {
            var conversations = new HashSet<string>();

            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            string sql = @"
                SELECT DISTINCT 
                    CASE 
                        WHEN FromUser = @username THEN ToUser
                        ELSE FromUser
                    END as OtherUser
                FROM PrivateMessages
                WHERE FromUser = @username OR ToUser = @username";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@username", username);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                conversations.Add(reader.GetString(0));
            }

            return conversations.ToList();
        }

        // Удаление старых сообщений (опционально)
        public void DeleteOldMessages(int daysToKeep = 30)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            string deleteOldPublic = @"
                DELETE FROM PublicMessages 
                WHERE Timestamp < datetime('now', '-' || @days || ' days')";

            string deleteOldPrivate = @"
                DELETE FROM PrivateMessages 
                WHERE Timestamp < datetime('now', '-' || @days || ' days')";

            using var command = new SqliteCommand(deleteOldPublic, connection);
            command.Parameters.AddWithValue("@days", daysToKeep);
            command.ExecuteNonQuery();

            command.CommandText = deleteOldPrivate;
            command.ExecuteNonQuery();
        }
    }
}