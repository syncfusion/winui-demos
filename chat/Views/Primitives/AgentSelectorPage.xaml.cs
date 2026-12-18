using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;
using System.Collections.ObjectModel;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>Code-behind for the AgentSelector sample. The control is used on its own, without an <see cref="SfAIAssistView"/>.</summary>
    public sealed partial class AgentSelectorPage : Page
    {
        private AssistAgentMode selectedAgent;

        public ObservableCollection<AssistAgentMode> AgentModes { get; }

        public AssistAgentMode SelectedAgent
        {
            get => selectedAgent;
            set
            {
                if (!ReferenceEquals(selectedAgent, value))
                {
                    selectedAgent = value;
                }
            }
        }
        public AgentSelectorPage()
        {

            AgentModes = new ObservableCollection<AssistAgentMode>
            {
                new AssistAgentMode
                {
                    Id = "general",
                    DisplayName = "General assistant",
                    Initials = "GA",
                    Description = "Answers everyday questions and drafts content",
                    ModelName = "Claude Sonnet",
                    Availability = AssistAgentAvailability.Available,
                    Tags = new[] { "Chat", "Summarize" },
                    IsBuiltIn = true
                },
                new AssistAgentMode
                {
                    Id = "research",
                    DisplayName = "Research agent",
                    Initials = "RA",
                    Description = "Searches the web and cites sources",
                    ModelName = "GPT-5",
                    Availability = AssistAgentAvailability.Busy,
                    StatusDetail = "3 tasks queued",
                    Tags = new[] { "Chat", "Web search" },
                    IsBuiltIn = true
                },
                new AssistAgentMode
                {
                    Id = "reviewer",
                    DisplayName = "Code reviewer",
                    Initials = "CR",
                    Description = "Reviews code and suggests improvements",
                    ModelName = "Claude Opus",
                    Availability = AssistAgentAvailability.Available,
                    Tags = new[] { "Code", "Review" },
                    IsBuiltIn = true
                }
            };

            SelectedAgent = AgentModes[0];

            this.InitializeComponent();

            // The control has no modes of its own. The host lists them: the three built-in ones and its own.
            var modes = new ObservableCollection<AssistAgentMode>(AssistAgentMode.CreateBuiltInModes());
            modes.Add(new AssistAgentMode
            {
                Id = "reviewer",
                DisplayName = "Reviewer",
                Description = "Reads code and reports findings. It never changes files.",
                IconGlyph = "\uE8A1",
                AllowedTools = new string[0],
            });
            agentSelector.AgentModes = AgentModes;
            agentSelector.SelectedAgentMode = SelectedAgent;
        }
    }
}
