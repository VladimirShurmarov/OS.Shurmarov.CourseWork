using ChatClient.MVVM.Core;
using ChatClient.MVVM.Model;
using ChatClient.Net;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;

namespace ChatClient.MVVM.ViewModel
{
    class MainViewModel : INotifyPropertyChanged
    {
        private string _username;
        private string _message;
        private bool _isConnected;
        private UserModel _selectedUser;
        private bool _isPrivateMode;

        // Общий чат
        public ObservableCollection<ChatMessage> PublicMessages { get; set; }

        // Словарь для хранения отдельных коллекций для каждого приватного чата
        // Ключ - имя собеседника, значение - коллекция сообщений
        private Dictionary<string, ObservableCollection<ChatMessage>> _privateChats;

        // Текущие отображаемые сообщения
        private ObservableCollection<ChatMessage> _currentMessages;
        public ObservableCollection<ChatMessage> CurrentMessages
        {
            get => _currentMessages;
            set
            {
                _currentMessages = value;
                OnPropertyChanged();
            }
        }

        // Текущий собеседник в приватном чате
        private string _currentPrivatePartner;

        public bool IsUsernameEnabled => !IsConnected;
        public ObservableCollection<UserModel> Users { get; set; }
        public ObservableCollection<string> Emojis { get; set; }

        public string Username
        {
            get => _username;
            set
            {
                _username = value;
                OnPropertyChanged();
                ConnectToServerCommand?.RaiseCanExecuteChanged();
            }
        }

        public string Message
        {
            get => _message;
            set
            {
                _message = value;
                OnPropertyChanged();
                SendCurrentCommand?.RaiseCanExecuteChanged();
            }
        }

        public UserModel SelectedUser
        {
            get => _selectedUser;
            set
            {
                if (_selectedUser != value)
                {
                    _selectedUser = value;
                    OnPropertyChanged();

                    // Переключаем режим чата
                    IsPrivateMode = value != null;

                    if (IsPrivateMode)
                    {
                        SwitchToPrivateChat(value);
                    }
                }
            }
        }

        public bool IsPrivateMode
        {
            get => _isPrivateMode;
            set
            {
                _isPrivateMode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SendButtonText));
                OnPropertyChanged(nameof(CurrentChatTitle));
            }
        }

        public string SendButtonText => IsPrivateMode ? "✉️ Личное" : "📢 Общий чат";

        public string CurrentChatTitle
        {
            get
            {
                if (IsPrivateMode && !string.IsNullOrEmpty(_currentPrivatePartner))
                    return $"Личный чат с {_currentPrivatePartner}";
                return "Общий чат";
            }
        }

        public RelayCommand ConnectToServerCommand { get; set; }
        public RelayCommand SendMessageCommand { get; set; }
        public RelayCommand SendPrivateMessageCommand { get; set; }
        public RelayCommand SendCurrentCommand { get; set; }
        public RelayCommand SwitchToPublicChatCommand { get; set; }

        private Server _server;

        public MainViewModel()
        {
            Users = new ObservableCollection<UserModel>();
            PublicMessages = new ObservableCollection<ChatMessage>();
            _privateChats = new Dictionary<string, ObservableCollection<ChatMessage>>();
            CurrentMessages = PublicMessages;

            Emojis = new ObservableCollection<string>
            {
                "😊", "😂", "❤️", "👍", "🎉", "😢", "😍", "🔥",
                "🎈", "⭐", "💡", "✅", "❌", "🙏", "😎", "💪",
                "🐱", "🐶", "🌸", "🌺", "🍕", "☕", "⚽", "🎮"
            };

            _server = new Server();
            _server.connectedEvent += UserConnected;
            _server.msgReceivedEvent += MessageReceived;
            _server.privateMsgReceivedEvent += PrivateMessageReceived;
            _server.userDisconnectEvent += RemoveUser;

            ConnectToServerCommand = new RelayCommand(o =>
            {
                _server.ConnectToServer(Username);
                IsConnected = true;
                LoadPublicChatHistory();
            },
            o => !string.IsNullOrEmpty(Username) && !IsConnected);

            SendMessageCommand = new RelayCommand(o =>
            {
                if (!string.IsNullOrEmpty(Message) && IsConnected)
                {
                    // 1. Сохраняем в БД (один раз)
                    DatabaseService.Instance.SavePublicMessage(Username, Message, true);

                    // 2. Добавляем в UI
                    var ownMessage = new ChatMessage
                    {
                        Username = Username,
                        Text = Message,
                        Timestamp = DateTime.Now,
                        IsOwnMessage = true,
                        IsPrivate = false
                    };
                    PublicMessages.Add(ownMessage);

                    // 3. Отправляем на сервер
                    _server.SendMessageToServer(Message);

                    Message = string.Empty;
                }
            });

            SendPrivateMessageCommand = new RelayCommand(o =>
            {
                if (!string.IsNullOrEmpty(Message) && IsConnected && SelectedUser != null)
                {
                    var targetUser = SelectedUser;
                    var messageText = Message;

                    // ЛОКАЛЬНО ДОБАВЛЯЕМ СООБЩЕНИЕ ДЛЯ НЕМЕДЛЕННОГО ОТОБРАЖЕНИЯ
                    var chatCollection = GetOrCreatePrivateChat(targetUser.Username);

                    var privateMsg = new ChatMessage
                    {
                        Username = Username,
                        Text = messageText,
                        Timestamp = DateTime.Now,
                        IsOwnMessage = true,
                        IsPrivate = true,
                        PrivateChatWith = targetUser.Username
                    };

                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        chatCollection.Add(privateMsg);
                    });

                    // Отправляем на сервер
                    _server.SendPrivateMessage(targetUser.UID, messageText);

                    Message = string.Empty;
                }
            }, o => !string.IsNullOrEmpty(Message) && IsConnected && SelectedUser != null);

            SendCurrentCommand = new RelayCommand(o =>
            {
                if (IsPrivateMode)
                    SendPrivateMessageCommand.Execute(o);
                else
                    SendMessageCommand.Execute(o);
            }, o => !string.IsNullOrEmpty(Message) && IsConnected && (!IsPrivateMode || SelectedUser != null));

            SwitchToPublicChatCommand = new RelayCommand(o =>
            {
                SwitchToPublicChat();
            });
        }

        // Получить или создать коллекцию для приватного чата с указанным пользователем
        private ObservableCollection<ChatMessage> GetOrCreatePrivateChat(string partnerName)
        {
            if (!_privateChats.ContainsKey(partnerName))
            {
                var newChat = new ObservableCollection<ChatMessage>();
                _privateChats[partnerName] = newChat;
                LoadPrivateChatHistory(partnerName, newChat);
            }
            return _privateChats[partnerName];
        }

        // Переключение на приватный чат
        private void SwitchToPrivateChat(UserModel user)
        {
            _currentPrivatePartner = user.Username;
            CurrentMessages = GetOrCreatePrivateChat(user.Username);
            OnPropertyChanged(nameof(CurrentMessages));
            OnPropertyChanged(nameof(CurrentChatTitle));
        }

        // Переключение на общий чат
        private void SwitchToPublicChat()
        {
            SelectedUser = null;
            _currentPrivatePartner = null;
            CurrentMessages = PublicMessages;
            OnPropertyChanged(nameof(CurrentMessages));
            OnPropertyChanged(nameof(CurrentChatTitle));
        }

        // Загрузка истории общего чата
        private void LoadPublicChatHistory()
        {
            try
            {
                var historyMessages = DatabaseService.Instance.LoadTodayPublicHistory(Username);
                Application.Current.Dispatcher.Invoke(() =>
                {
                    PublicMessages.Clear();
                    foreach (var message in historyMessages)
                    {
                        PublicMessages.Add(message);
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки истории: {ex.Message}");
            }
        }

        // Загрузка истории приватного чата
        private void LoadPrivateChatHistory(string withUser, ObservableCollection<ChatMessage> targetCollection)
        {
            try
            {
                var historyMessages = DatabaseService.Instance.LoadPrivateHistory(Username, withUser);
                Application.Current.Dispatcher.Invoke(() =>
                {
                    targetCollection.Clear();
                    foreach (var message in historyMessages)
                    {
                        targetCollection.Add(message);
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки личной истории: {ex.Message}");
            }
        }

        // Универсальный парсер сообщений
        private ChatMessage ParseHistoryLineUniversal(string line)
        {
            try
            {
                if (string.IsNullOrEmpty(line) || line.Length < 12)
                    return null;

                string timeStr = line.Substring(0, 8);
                if (!DateTime.TryParse(timeStr, out DateTime timestamp))
                    timestamp = DateTime.Now;

                int startBracket = line.IndexOf('[');
                int endBracket = line.IndexOf(']');

                if (startBracket == -1 || endBracket == -1)
                    return null;

                string username = line.Substring(startBracket + 1, endBracket - startBracket - 1);

                string searchPattern = "]: ";
                int messageStart = line.IndexOf(searchPattern);

                if (messageStart == -1)
                    return null;

                string text = line.Substring(messageStart + searchPattern.Length);

                return new ChatMessage
                {
                    Username = username,
                    Text = text,
                    Timestamp = timestamp,
                    IsOwnMessage = false,
                    IsPrivate = false
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка парсинга: {ex.Message}");
                return null;
            }
        }

        public bool IsConnected
        {
            get => _isConnected;
            set
            {
                _isConnected = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsUsernameEnabled));
                SendCurrentCommand?.RaiseCanExecuteChanged();
            }
        }

        private void RemoveUser()
        {
            var uid = _server.PacketReader.ReadMessage();
            var user = Users.Where(x => x.UID == uid).FirstOrDefault();
            Application.Current.Dispatcher.Invoke(() => Users.Remove(user));
        }

        private void MessageReceived()
        {
            var msg = _server.PacketReader.ReadMessage();
            var username = _server.PacketReader.ReadMessage();
            var messageText = msg;

            Application.Current.Dispatcher.Invoke(() =>
            {
                // Только для чужих сообщений
                if (username != Username)
                {
                    var chatMessage = new ChatMessage
                    {
                        Username = username,
                        Text = messageText,
                        Timestamp = DateTime.Now,
                        IsOwnMessage = false,
                        IsPrivate = false
                    };

                    PublicMessages.Add(chatMessage);
                }
            });
        }

        // ПОЛУЧЕНИЕ ПРИВАТНЫХ СООБЩЕНИЙ - КЛЮЧЕВОЙ МЕТОД
        private void PrivateMessageReceived()
        {
            var fromUser = _server.PacketReader.ReadMessage();
            var msg = _server.PacketReader.ReadMessage();

            System.Diagnostics.Debug.WriteLine($"Получено личное сообщение от {fromUser}: {msg}");

            // ЕСЛИ ЭТО НАШЕ СООБЩЕНИЕ, ВОЗВРАЩЁННОЕ ОТ СЕРВЕРА - ИГНОРИРУЕМ (уже добавили локально)
            if (fromUser == Username)
            {
                System.Diagnostics.Debug.WriteLine($"Игнорируем своё сообщение, вернувшееся от сервера");
                return;
            }

            // Получаем коллекцию для этого чата
            var chatCollection = GetOrCreatePrivateChat(fromUser);

            var privateMsg = new ChatMessage
            {
                Username = fromUser,
                Text = msg,
                Timestamp = DateTime.Now,
                IsOwnMessage = false,
                IsPrivate = true,
                PrivateChatWith = fromUser
            };

            Application.Current.Dispatcher.Invoke(() =>
            {
                chatCollection.Add(privateMsg);
                DatabaseService.Instance.SavePrivateMessage(fromUser, Username, msg, false);

                // Если открыт чат с этим пользователем, сообщение уже видно
                if (_currentPrivatePartner != fromUser)
                {
                    System.Diagnostics.Debug.WriteLine($"Новое сообщение от {fromUser} (текущий чат: {_currentPrivatePartner ?? "общий"})");
                }
            });
        }

        private void UserConnected()
        {
            var user = new UserModel
            {
                Username = _server.PacketReader.ReadMessage(),
                UID = _server.PacketReader.ReadMessage()
            };

            if (!Users.Any(x => x.UID == user.UID) && user.Username != Username)
            {
                Application.Current.Dispatcher.Invoke(() => Users.Add(user));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}