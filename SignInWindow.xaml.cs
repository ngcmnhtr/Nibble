using System.Windows;
using Microsoft.Data.SqlClient;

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

    private async void SubmitButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        var username = UsernameBox.Text.Trim();
        var password = PasswordInput.Password;
        if (username == "" || password == "")
        {
            ErrorText.Text = "Enter a username and password.";
            return;
        }

        int? userId;
        SubmitButton.IsEnabled = SwitchButton.IsEnabled = false; // One try at a time.
        try
        {
            userId = isCreating ? await CreateAccount(username, password) : await SignIn(username, password);
        }
        catch (SqlException)
        {
            ErrorText.Text = $"Couldn't open the Nibble database on {SubscriptionStore.ServerName}. " +
                "Check that SQL Server is running and that you've run Database.sql. " +
                "If your server has another name, set NIBBLE_SERVER to it and restart Nibble.";
            return;
        }
        finally
        {
            SubmitButton.IsEnabled = SwitchButton.IsEnabled = true;
        }
        if (userId is null) return;

        new MainWindow(userId.Value).Show();
        Close();
    }

    private async Task<int?> SignIn(string username, string password)
    {
        var userId = await Task.Run(() => accounts.SignIn(username, password));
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

    private async Task<int?> CreateAccount(string username, string password)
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

        var userId = await Task.Run(() => accounts.CreateAccount(username, password));
        if (userId is null) ErrorText.Text = "That username is taken.";
        return userId;
    }
}
