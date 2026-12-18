#region Copyright Syncfusion® Inc. 2001-2025.
// Copyright Syncfusion® Inc. 2001-2025. All rights reserved.
// Use of this code is subject to the terms of our license.
// A copy of the current license can be obtained at any time by e-mailing
// licensing@syncfusion.com. Any infringement will be prosecuted under
// applicable laws. 
#endregion
using Syncfusion.DemosCommon.WinUI;
using System;
using System.Collections.Generic;

namespace Syncfusion.ChatDemos.WinUI
{
    public class SamplesConfiguration
    {
        public SamplesConfiguration()
        {
            DemoInfo chatAIAssistView = new DemoInfo()
            {
                Name = "Getting Started",
                Category = "Chat",
                Description = "This sample demonstrates the default functionality of the AIAssistView component, offering a simple chat interface for communicating with an AI service. ",
                DemoView = typeof(Views.AssistView),
                DemoType = DemoTypes.AISamples | DemoTypes.None,
                ShowInfoPanel = false,
            };

            DemoInfo composeView = new DemoInfo()
            {
                Name = "Reservation",
                Category = "Chat",
                Description = "This sample demonstrates a reservation chatbot that provide a user-friendly interface for booking appointments and managing reservations.",
                DemoView = typeof(Views.ComposeView),
                DemoType = DemoTypes.AISamples | DemoTypes.None,
                ShowInfoPanel = false,
            };

            DemoInfo chatAIIntegration = new DemoInfo()
            {
                Name = "Flyout",
                Category = "Chat",
                Description = "This example showcases how to host the AIAssistView in a flyout, seamlessly integrating it into an application while minimizing space usage.",
                DemoView = typeof(Views.Overview),
                DemoType = DemoTypes.AISamples | DemoTypes.None,
                ShowInfoPanel = false,
            };

            DemoInfo chatConversationHistory = new DemoInfo()
            {
                Name = "Conversation History",
                Category = "Chat",
                Description = "This sample demonstrates the conversation history support in the AIAssistView component, which lets users browse and switch between past conversations from a side navigation pane.",
                DemoView = typeof(Views.ConversationHistory),
                DemoType = DemoTypes.AISamples | DemoTypes.None,
                ShowInfoPanel = false,
            };

            DemoInfo chatContextModels = new DemoInfo()
            {
                Name = "Context, Telemetry and Models",
                Category = "Chat",
                Description = "This sample shows the context window usage indicator, response details and the model selector of the AIAssistView component, using scripted replies.",
                DemoView = typeof(Views.ContextModelsView),
                DemoType = DemoTypes.AISamples | DemoTypes.None,
                ShowInfoPanel = false,
            };

            DemoInfo chatErrorShowcase = new DemoInfo()
            {
                Name = "Error Showcase",
                Category = "Chat",
                Description = "This sample shows how the AIAssistView component reports errors and how users recover with Retry, Continue, offline queuing and token limits.",
                DemoView = typeof(Views.ErrorShowcase),
                DemoType = DemoTypes.AISamples | DemoTypes.None,
                ShowInfoPanel = false,
            };

            DemoInfo chatToolsCall = new DemoInfo()
            {
                Name = "Tools Call",
                Category = "Chat",
                Description = "This sample shows tool calls in the AIAssistView component: execution states, approval cards, parallel calls and failures.",
                DemoView = typeof(Views.ToolsCallView),
                DemoType = DemoTypes.AISamples | DemoTypes.New,
                ShowInfoPanel = false,
            };

            DemoInfo chatAgentActivity = new DemoInfo()
            {
                Name = "Agent Activity",
                Category = "Chat",
                Description = "This sample shows what an agent does while it answers: reasoning, plan steps, tool calls, actions, checkpoints and a trace of the run.",
                DemoView = typeof(Views.AgentActivityView),
                DemoType = DemoTypes.AISamples | DemoTypes.New,
                ShowInfoPanel = false,
            };

            DemoInfo chatSkillsConnectors = new DemoInfo()
            {
                Name = "Skills & Connectors",
                Category = "Chat",
                Description = "This sample shows the skills and connectors page of the AIAssistView component. Connectors give the assistant tools, and skills bundle instructions with the tools they need.",
                DemoView = typeof(Views.SkillsConnectorsView),
                DemoType = DemoTypes.AISamples | DemoTypes.New,
                ShowInfoPanel = false,
            };

            DemoInfo chatVoiceSpeech = new DemoInfo()
            {
                Name = "Voice and Speech",
                Category = "Chat",
                Description = "This sample shows speech input and voice mode in the AIAssistView component: listening, processing, success and failure states, read aloud and a hands-free conversation.",
                DemoView = typeof(Views.VoiceSpeechView),
                DemoType = DemoTypes.AISamples | DemoTypes.None,
                ShowInfoPanel = false,
            };

            DemoInfo chatMathDiagrams = new DemoInfo()
            {
                Name = "Math and Diagrams",
                Category = "Chat",
                Description = "This sample shows math equations and mermaid diagrams in AIAssistView replies. The built-in markdown viewer draws them, with offline answers for the suggested prompts.",
                DemoView = typeof(Views.MathDiagramsView),
                DemoType = DemoTypes.AISamples | DemoTypes.New,
                ShowInfoPanel = false,
            };

            DemoInfo chatReasoning = new DemoInfo()
            {
                Name = "Reasoning",
                Category = "Chat",
                Description = "This sample shows the reasoning summary in the AIAssistView component. The reply shows what the assistant is thinking, then collapses it when the answer starts. The reasoning comes from the connected AI service, with built-in reasoning for the suggested prompts.",
                DemoView = typeof(Views.ReasoningView),
                DemoType = DemoTypes.AISamples | DemoTypes.New,
                ShowInfoPanel = false,
            };

            DemoInfo chatProperties = new DemoInfo()
            {
                Name = "Properties",
                Category = "Chat",
                Description = "This sample shows the properties of the AIAssistView component. Turn options on and off to change the conversation panel, the reply, the composer and the speech features.",
                DemoView = typeof(Views.PropertiesView),
                DemoType = DemoTypes.AISamples | DemoTypes.None,
                ShowInfoPanel = false,
            };

            DemoInfo generativeUI = new DemoInfo()
            {
                Name = "Generative UI",
                Category = "Chat",
                Description = "This sample demonstrates the generative UI support in the AIAssistView component, which allows users to interact with AI-generated content in a more natural way.",
                DemoView = typeof(Views.GenerativeUI),
                DemoType = DemoTypes.AISamples | DemoTypes.New,
                ShowInfoPanel = false,
            };

            DemoInfo PrimitiveSample(string name, string description, Type view) => new DemoInfo()
            {
                Name = name,
                Category = "Chat",
                Description = description,
                DemoView = view,
                DemoType = DemoTypes.New,
                ShowInfoPanel = false,
            };

            var primitiveDemos = new List<DemoInfo>()
            {
                PrimitiveSample("Prompt Input", "A composer with a send and stop button, attachments, a model selector, a voice mode button and a context usage indicator.", typeof(Views.PromptInputPage)),
                PrimitiveSample("Model Selector", "A button that opens a list of models, with unavailable models and a ModelChanging event that can cancel a pick.", typeof(Views.ModelSelectorPage)),
                PrimitiveSample("Approval Card", "A card that asks the user to approve, edit or reject an action before the host runs it.", typeof(Views.ApprovalCardPage)),
                PrimitiveSample("Citation Viewer", "A chip that lists the sources of a reply, found in markdown text or given as a list.", typeof(Views.CitationViewerPage)),
                PrimitiveSample("Conversation Manager", "A list of saved conversations, grouped by date, with pin, archive, rename and delete.", typeof(Views.ConversationManagerPage)),
                PrimitiveSample("Tools Call", "Tool calls on their own, without a chat: running and finished states, an approval card, and results.", typeof(Views.ToolsCallPage)),
                PrimitiveSample("Agent Selector", "A button that shows the current agent mode and opens a list of modes, such as Agent, Ask and Plan.", typeof(Views.AgentSelectorPage)),
                PrimitiveSample("Agent Trace", "A timeline of one agent run: model calls, tool calls, sub-agents and approvals, with duration, tokens and cost.", typeof(Views.AgentTracePage)),
                PrimitiveSample("Agent Activity", "Shows what an agent did while it answered: status, reasoning, plan and tool calls.", typeof(Views.AgentActivityPage)),
                PrimitiveSample("GenerativeUI", "Draws a login form from a JSON payload that a model produced. The app decides what the Sign in action does.", typeof(Views.GenerativeUIPage)),
                
            };

            var primitives = new ControlInfo()
            {
                Control = DemoControl.AIAssistViewPrimitives,
                ControlCategory = ControlCategory.Miscellaneous,
                ControlBadge = ControlBadge.New,
                Description = "The primitive controls of the Syncfusion® WinUI AIAssistView library, such as PromptInputView, AgentActivityView and ApprovalCard. Each one works on its own, without the chat control.",
                Glyph = "\uE728",
                ImageSource = "aiassistview.png",
            };
            primitives.Demos.AddRange(primitiveDemos);

            var chat = new ControlInfo()
            {
                Control = DemoControl.SfAIAssistView,
                ControlCategory = ControlCategory.Miscellaneous,
                ControlBadge = ControlBadge.Updated,
                Description = "The Syncfusion® WinUI AIAssistView control offers an adaptable interface for integrating AI-driven assistance directly within your application, enhancing user experience and productivity.",
                Glyph = "\uE728",
                ImageSource = "aiassistview.png",
            };
            chat.Demos.Add(chatAIAssistView);
            chat.Demos.Add(chatAIIntegration);
            chat.Demos.Add(chatConversationHistory);
            chat.Demos.Add(chatReasoning);
            chat.Demos.Add(chatToolsCall);
            chat.Demos.Add(chatAgentActivity);
            chat.Demos.Add(chatSkillsConnectors);
            chat.Demos.Add(generativeUI);
            chat.Demos.Add(chatMathDiagrams);
            //chat.Demos.Add(chatContextModels);
            //chat.Demos.Add(chatProperties);
            //chat.Demos.Add(chatErrorShowcase);
            //chat.Demos.Add(chatVoiceSpeech);

            var controlInfo = new List<ControlInfo>()
            {
                chat,
                primitives,
            
            };
            DemoHelper.ControlInfos.AddRange(controlInfo);
        }
    }
}
