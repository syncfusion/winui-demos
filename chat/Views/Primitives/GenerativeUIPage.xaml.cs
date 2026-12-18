using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>Code-behind for the GenerativeUI sample: a login form drawn from a JSON payload.</summary>
    public sealed partial class GenerativeUIPage : Page
    {
        // An element tree with data bindings, two text boxes, a check box and a button.
        // The control never runs the signIn action. The page decides what it means.
        private const string LoginPayload = """
        {
          "root": "card",
          "data": { "login": { "email": "", "password": "", "remember": false } },
          "elements": {
            "card":     { "type": "Card", "props": { "title": "Sign in" }, "children": ["email", "password", "remember", "signin"] },
            "email":    { "type": "TextInput", "props": { "name": "email", "label": "Email", "inputType": "Email", "placeholder": "name@example.com", "value": { "$bind": "/login/email" } } },
            "password": { "type": "TextInput", "props": { "name": "password", "label": "Password", "inputType": "Password", "value": { "$bind": "/login/password" } } },
            "remember": { "type": "Checkbox", "props": { "name": "remember", "label": "Remember me", "checked": { "$bind": "/login/remember" } } },
            "signin":   { "type": "Button", "props": { "label": "Sign in", "variant": "Primary" },
                          "on": { "press": { "action": "signIn", "params": { "email": { "$bind": "/login/email" }, "remember": { "$bind": "/login/remember" } } } } }
          }
        }
        """;

        public GenerativeUIPage()
        {
            this.InitializeComponent();
            generated.AllowedActions = ViewModel.AllowedActions;
            generated.Payload = LoginPayload;
        }

        private PrimitivesViewModel ViewModel => (PrimitivesViewModel)this.DataContext;

        private void Generated_Action(object sender, GenerativeUIActionEventArgs e)
        {
            // The password is left out of the params on purpose. A real app reads it from its own state.
            result.Text = $"Action \"{e.Action}\" raised by \"{e.NodeId}\". Params: {e.Params}";
        }
    }
}
