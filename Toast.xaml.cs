using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Nibble;

/// <summary>
/// A short message with one action, such as Undo. It leaves by itself unless the mouse or focus is on it.
/// </summary>
public partial class Toast : UserControl
{
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(10) };
    private Action? action;

    public bool IsOpen { get; private set; }
    public bool CanUndo { get; private set; }

    public Toast()
    {
        InitializeComponent();
        timer.Tick += (_, _) =>
        {
            if (!IsMouseOver && !IsKeyboardFocusWithin) Close();
        };
    }

    public void ShowUndo(string message, Action undo)
    {
        Show(message, "Undo", undo);
        ActionButton.Tag = "Ctrl+Z";
        CanUndo = true;
    }

    public void Show(string message, string actionText = "", Action? action = null)
    {
        this.action = action;
        CanUndo = false;
        MessageText.Text = message;
        ActionButton.Content = actionText;
        ActionButton.Tag = null;
        ActionButton.Visibility = action is null ? Visibility.Collapsed : Visibility.Visible;

        if (Visibility != Visibility.Visible)
        {
            Visibility = Visibility.Visible;
            Motion.MoveTo(this, 0, 16, 0);
        }
        IsOpen = true;
        Motion.MoveTo(this, 1, 0, 200);
        timer.Stop();
        timer.Start();

        // Tells screen readers about the message.
        UIElementAutomationPeer.CreatePeerForElement(MessageText)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    public void RunAction()
    {
        var run = action;
        Close();
        run?.Invoke();
    }

    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        CanUndo = false;
        action = null;
        timer.Stop();
        Motion.MoveTo(this, 0, 16, 150, () =>
        {
            // A new message may have arrived while this one was leaving.
            if (!IsOpen) Visibility = Visibility.Collapsed;
        });
    }

    private void ActionButton_Click(object sender, RoutedEventArgs e) => RunAction();

    private void DismissButton_Click(object sender, RoutedEventArgs e) => Close();
}
