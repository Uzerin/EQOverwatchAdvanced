namespace EQOverwatch.App.Help;

public static partial class HelpPages
{
    /// <summary>This edition's own help: auto-press, on the Settings, Alerts page next to its Advanced… button.</summary>
    static partial void AddEditionPages(ref string text) => text += """

        # Settings
        ## Alerts
        ### Auto-press on my CH turn
        Advanced… opens the auto-press window. It presses your Complete Heal hotbar key on your turn in a CH chain, only while EverQuest is the window in front; the mouse is never touched. Set the CH key (and an optional assist key), then choose when: on the chat cue with your position tag, or every set number of seconds after your own last Complete Heal. A toggle hotkey turns it on and off from any program, and a red outline shows round the CH Chain overlay while it is on. Check your server's rules on automation before using it.
        """;
}
