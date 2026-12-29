using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Nibble;

/// <summary>
/// The Ctrl+K menu: type to filter, arrows to move, Enter to run, Esc to close.
/// </summary>
public partial class CommandMenu : UserControl
{
    private List<MenuCommand> commands = [];
    private IInputElement? previousFocus;

    public bool IsOpen { get; private set; }

    public CommandMenu() => InitializeComponent();

    public void Open(List<MenuCommand> commands)
    {
        this.commands = commands;
        if (!IsOpen) previousFocus = Keyboard.FocusedElement;
        IsOpen = true;
        SearchBox.Text = "";
        ShowMatches();

        if (Visibility != Visibility.Visible)
        {
            Visibility = Visibility.Visible;
            Motion.MoveTo(this, 0, -8, 0);
        }
        Motion.MoveTo(this, 1, 0, 120);
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () => SearchBox.Focus());
    }

    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        previousFocus?.Focus();
        Motion.MoveTo(this, 0, -8, 100, () =>
        {
            if (!IsOpen) Visibility = Visibility.Collapsed;
        });
    }

    // Every typed word has to appear somewhere in the title.
    private void ShowMatches()
    {
        var words = SearchBox.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var matches = commands
            .Where(c => words.All(w => c.Title.Contains(w, StringComparison.CurrentCultureIgnoreCase)))
            .ToList();
        CommandList.ItemsSource = matches;
        CommandList.SelectedIndex = matches.Count > 0 ? 0 : -1;
        NoMatchText.Visibility = matches.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void RunSelected()
    {
        if (CommandList.SelectedItem is not MenuCommand command) return;

        Close();
        command.Run();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ShowMatches();

    private void Menu_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                Close();
                break;
            case Key.Enter:
                RunSelected();
                break;
            case Key.Down or Key.Up when CommandList.Items.Count > 0:
                var step = e.Key == Key.Down ? 1 : CommandList.Items.Count - 1;
                CommandList.SelectedIndex = (CommandList.SelectedIndex + step) % CommandList.Items.Count;
                CommandList.ScrollIntoView(CommandList.SelectedItem);
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    private void CommandItem_Click(object sender, MouseButtonEventArgs e)
    {
        CommandList.SelectedItem = ((ListBoxItem)sender).DataContext;
        RunSelected();
    }

    private void Backdrop_MouseDown(object sender, MouseButtonEventArgs e) => Close();
}
