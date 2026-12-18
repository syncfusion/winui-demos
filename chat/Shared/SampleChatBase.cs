using Microsoft.UI.Xaml;
using Syncfusion.UI.Xaml.Chat;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Syncfusion.ChatDemos.WinUI
{
    /// <summary>
    /// Base view model for the feature samples. It holds the chat state every sample binds to:
    /// the current user, the message list, the suggestions and the typing indicator.
    /// </summary>
    internal abstract class SampleChatBase : INotifyPropertyChanged
    {
        private Author bot;
        private bool showTypingIndicator;

        protected SampleChatBase()
        {
            CurrentUser = new Author { Name = "John" };
            Chats = new ObservableCollection<object>();
            Suggestion = new ObservableCollection<string>();
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public Author CurrentUser { get; }

        public ObservableCollection<object> Chats { get; }

        public ObservableCollection<string> Suggestion { get; }

        /// <summary>The icon template of the assistant. XAML sets it after the constructor has run.</summary>
        public DataTemplate AIIcon { get; set; }

        public bool ShowTypingIndicator
        {
            get => showTypingIndicator;
            set => Set(ref showTypingIndicator, value);
        }

        /// <summary>The author of assistant messages. It is created on first use because <see cref="AIIcon"/> is set late.</summary>
        protected Author Bot => bot ??= new Author { Name = "Bot", ContentTemplate = AIIcon };

        protected void Set<T>(ref T field, T value, [CallerMemberName] string name = null)
        {
            if (!System.Collections.Generic.EqualityComparer<T>.Default.Equals(field, value))
            {
                field = value;
                RaisePropertyChanged(name);
            }
        }

        protected void RaisePropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
