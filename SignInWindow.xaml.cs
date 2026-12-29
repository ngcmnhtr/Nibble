using System.Windows;

namespace Nibble;

/// <summary>
/// The first window: sign in, or switch to creating an account.
/// </summary>
public partial class SignInWindow : Window
{
    private readonly AccountService accounts = new();
    private bool isCreating;

    public SignInWindow()
    {
        InitializeComponent();
        UsernameBox.Focus();
    }

    private void SwitchButton_Click(object sender, RoutedEventArgs e)
    {
        isCreating = !isCreating;
        Title = isCreating ? "Nibble: create account" : "Nibble: sign in";
        RepeatPanel.Visibility = isCreating ? Visibility.Visible : Visibility.Collapsed;
        if (isCreating) Motion.Enter(RepeatPanel, -8, 180);
        SubmitButton.Content = isCreating ? "Create account" : "Sign in";
        SwitchButton.Content = isCreating ? "I have an account" : "New here?";
        RepeatInput.Clear();
        ErrorText.Text = "";
    }

    private void SubmitButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        var username = UsernameBox.Text.Trim();
        var password = PasswordInput.Password;
        if (username == "" || password == "")
        {
            ErrorText.Text = "Enter a username and password.";
            return;
        }

        var userId = isCreating ? CreateAccount(username, password) : SignIn(username, password);
        if (userId is null) return;

        new MainWindow(userId.Value).Show();
        Close();
    }

    private int? SignIn(string username, string password)
    {
        var userId = accounts.SignIn(username, password);
        if (userId is null)
        {
            // One message for every reason, so it never shows which usernames exist.
            ErrorText.Text = "Couldn't sign in. Check your username and password. " +
                "After 5 wrong passwords, an account is locked for 15 minutes.";
            PasswordInput.Clear();
            PasswordInput.Focus();
        }
        return userId;
    }

    private int? CreateAccount(string username, string password)
    {
        if (password.Length < AccountService.MinPasswordLength)
        {
            ErrorText.Text = $"Use at least {AccountService.MinPasswordLength} characters for the password.";
            return null;
        }

        if (password != RepeatInput.Password)
        {
            ErrorText.Text = "The two passwords don't match.";
            return null;
        }

        var userId = accounts.CreateAccount(username, password);
        if (userId is null) ErrorText.Text = "That username is taken.";
        return userId;
    }
}
