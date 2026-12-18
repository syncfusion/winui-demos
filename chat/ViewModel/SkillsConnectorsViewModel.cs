
using Microsoft.UI.Xaml.Media;
using Syncfusion.UI.Xaml.Chat;
using System.Collections.ObjectModel;
using Windows.UI;

namespace Syncfusion.ChatDemos.WinUI
{
    /// <summary>View model for the Skills and Connectors sample: the conversation history view model plus the connectors and skills.</summary>
    internal sealed class SkillsConnectorsViewModel : ConversationHistoryViewModel
    {
        public ObservableCollection<AssistConnector> Connectors { get; } = new ObservableCollection<AssistConnector>
        {
            new AssistConnector
            {
                Id = "web",
                Name = "Web search",
                Initials = "WS",
                Kind = "OpenAI built-in",
                Description = "Search the web for current information.",
                BadgeBackground = Brush(0x10, 0x7C, 0x10),
                IsEnabled = false,
                Tools =
                {
                    new AssistConnectorTool
                    {
                        Name = "web_search",
                        Description = "Searches the web and returns the top results.",
                        Permission = AssistToolPermission.UseConnectorDefault,
                    },
                },
            },
            new AssistConnector
            {
                Id = "clock",
                Name = "World clock",
                Initials = "WC",
                Kind = "App function",
                Description = "Local time in any time zone.",
                BadgeBackground = Brush(0x00, 0x78, 0xD4),
                IsEnabled = true,
                Tools =
                {
                    new AssistConnectorTool
                    {
                        Name = "get_local_time",
                        Description = "Current date and time in an IANA time zone, for example Asia/Tokyo.",
                        Permission = AssistToolPermission.AlwaysAllow,
                    },
                },
            },
        };

        // Shown on the Skills tab and in the "/" popup.
        public ObservableCollection<AssistSkill> Skills { get; } = new ObservableCollection<AssistSkill>
        {
            new AssistSkill
            {
                Name = "Explain simply",
                Command = "/explain",
                Description = "Explain a topic for a beginner.",
                ToolsSummary = "No tools \u00B7 model only",
            },
            new AssistSkill
            {
                Name = "Summarize",
                Command = "/summarize",
                Description = "Summarize the text in three bullets.",
                ToolsSummary = "No tools \u00B7 model only",
            },
        };

        private static SolidColorBrush Brush(byte r, byte g, byte b) => new SolidColorBrush(Color.FromArgb(0xFF, r, g, b));
    }
}
