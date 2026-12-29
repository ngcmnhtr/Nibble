using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Nibble
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly int currentUserId;
        private readonly SubscriptionStore store = new();

        public MainWindow(int userId)
        {
            currentUserId = userId;
            InitializeComponent();
            LoadSubscriptions();
        }

        private void LoadSubscriptions()
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var subscriptions = store.GetSubscriptions(currentUserId)
                .OrderBy(s => s.GetNextCharge(today))
                .ThenBy(s => s.Name)
                .ToList();
            SubscriptionsGrid.ItemsSource = subscriptions;
            Title = $"Nibble: {subscriptions.Count} subscriptions";

            var warnings = subscriptions.Select(s => s.GetWarning(today)).OfType<string>().ToList();
            WarningsList.ItemsSource = warnings;
            WarningsPanel.Visibility = warnings.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var form = new SubscriptionWindow(store.GetCategories()) { Owner = this };
            if (form.ShowDialog() != true) return;

            store.AddSubscription(form.Subscription, currentUserId);
            LoadSubscriptions();
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (GetSelected() is not Subscription selected) return;

            var form = new SubscriptionWindow(store.GetCategories(), selected) { Owner = this };
            if (form.ShowDialog() != true) return;

            if (!store.UpdateSubscription(form.Subscription, currentUserId))
                MessageBox.Show(this, "That subscription couldn't be changed.", "Nibble");
            LoadSubscriptions();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            if (GetSelected() is not Subscription selected) return;

            var answer = MessageBox.Show(this,
                $"Mark {selected.Name} as cancelled? This only updates Nibble, so cancel with the company too.",
                "Nibble", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
            if (answer != MessageBoxResult.Yes) return;

            if (!store.CancelSubscription(selected.SubscriptionId, currentUserId))
                MessageBox.Show(this, "That subscription couldn't be cancelled.", "Nibble");
            LoadSubscriptions();
        }

        private Subscription? GetSelected()
        {
            if (SubscriptionsGrid.SelectedItem is Subscription selected) return selected;

            MessageBox.Show(this, "Pick a subscription first.", "Nibble");
            return null;
        }
    }
}
