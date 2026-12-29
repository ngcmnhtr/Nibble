using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Data.SqlClient;

namespace Nibble
{
    /// <summary>
    /// The home window. Changes show at once and are saved in the background.
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly int currentUserId;
        private readonly SubscriptionStore store = new();
        private readonly SemaphoreSlim saveQueue = new(1, 1); // One save at a time, in order.

        // The last list known to be saved. It stays on screen while newer data loads.
        private List<Subscription> savedList = [];

        // Changes still being saved. They are drawn on top of the saved list, so a failed one just drops out.
        private readonly List<Action<List<Subscription>>> pendingChanges = [];

        private List<Category> categories = [];
        private string shownData = "";

        private bool hasLoaded;
        private bool isRefreshing;
        private bool refreshAgain;
        private bool closeWhenSaved;

        public MainWindow(int userId)
        {
            currentUserId = userId;
            InitializeComponent();

            Motion.StartPulse(ListSkeleton);
            Motion.StartPulse(TotalSkeleton);
            Motion.Enter(PageContent, 10, 250);
            Loaded += async (_, _) => await RefreshAsync();
            Activated += async (_, _) => await RefreshAsync();
        }

        // Loads in the background and leaves what's on screen alone unless something changed.
        private async Task RefreshAsync()
        {
            if (isRefreshing || pendingChanges.Count > 0)
            {
                refreshAgain = true;
                return;
            }

            isRefreshing = true;
            refreshAgain = false;
            try
            {
                var (newSubscriptions, newCategories) = await Task.Run(() =>
                    (store.GetSubscriptions(currentUserId), store.GetCategories()));

                categories = newCategories; // Ready for the form, so it opens without waiting.
                if (pendingChanges.Count > 0 || refreshAgain) refreshAgain = true; // This data may miss a newer change.
                else
                {
                    savedList = newSubscriptions;
                    hasLoaded = true;
                    ShowSubscriptions();
                }
            }
            catch (Exception ex) when (IsDatabaseError(ex))
            {
                refreshAgain = false;
                if (!toast.IsOpen)
                    toast.Show(hasLoaded ? "Couldn't refresh. This is the last list Nibble loaded."
                                         : "Couldn't load your subscriptions.",
                        "Try again", async () => await RefreshAsync());
            }
            finally
            {
                isRefreshing = false;
            }

            if (refreshAgain && pendingChanges.Count == 0) await RefreshAsync();
        }

        private void ShowSubscriptions()
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var current = savedList.ToList();
            pendingChanges.ForEach(change => change(current));
            var sorted = current.OrderBy(s => s.GetNextCharge(today)).ThenBy(s => s.Name).ToList();

            var data = string.Join("\n", sorted.Select(s =>
                $"{s.SubscriptionId}|{s.CategoryId}|{s.CategoryName}|{s.Name}|{s.PriceCents}|{s.CycleMonths}|{s.FirstChargeDate}|{s.WarnDays}"));
            data = $"{today}\n{data}";
            if (data == shownData) return;
            var isFirst = shownData == "";
            shownData = data;

            var selected = SubscriptionsGrid.SelectedItem as Subscription;
            SubscriptionsGrid.ItemsSource = sorted;
            if (selected is not null) SubscriptionsGrid.SelectedItem = sorted.Find(s => IsSame(s, selected));

            Title = sorted.Count == 1 ? "Nibble: 1 subscription" : $"Nibble: {sorted.Count} subscriptions";
            EmptyMessage.Visibility = sorted.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            SubscriptionsGrid.Visibility = sorted.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            RowActions.Visibility = SubscriptionsGrid.Visibility;

            var totals = CategoryTotal.FromSubscriptions(sorted);
            CategoryTotalsList.ItemsSource = totals;
            MonthlyTotalText.Text = Money.Format(totals.Sum(t => t.MonthlyCents));
            YearlyTotalText.Text = $"{Money.Format(sorted.Sum(s => s.YearlyCents))} a year";

            var warnings = sorted.Select(s => s.GetWarning(today)).OfType<string>().ToList();
            WarningsList.ItemsSource = warnings;
            WarningsPanel.Visibility = warnings.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

            if (isFirst) HideSkeletons();
        }

        private void HideSkeletons()
        {
            foreach (var skeleton in new UIElement[] { ListSkeleton, TotalSkeleton })
            {
                Motion.StopPulse(skeleton);
                skeleton.Visibility = Visibility.Collapsed;
            }
            AddButton.IsEnabled = true;
            Motion.Enter(ListArea, 0, 200);
        }

        // Shows the change now, saves it in the background, and drops it if the save fails.
        private async Task SaveAsync(Action<List<Subscription>> change, Func<bool> save, string failure)
        {
            pendingChanges.Add(change);
            ShowSubscriptions();

            await saveQueue.WaitAsync();
            bool isSaved;
            try
            {
                isSaved = await Task.Run(save);
            }
            catch (Exception ex) when (IsDatabaseError(ex))
            {
                isSaved = false;
            }
            finally
            {
                saveQueue.Release();
            }

            pendingChanges.Remove(change);
            if (isSaved) change(savedList);
            ShowSubscriptions();

            if (!isSaved)
            {
                closeWhenSaved = false;
                toast.Show(failure, "Try again", async () => await SaveAsync(change, save, failure));
            }

            if (pendingChanges.Count > 0) return;
            if (closeWhenSaved) Close();
            else await RefreshAsync();
        }

        private static bool IsDatabaseError(Exception ex) => ex is SqlException or InvalidOperationException;

        // Closing waits for unfinished saves, so a change on screen is never lost.
        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            base.OnClosing(e);
            if (pendingChanges.Count == 0) return;

            closeWhenSaved = true;
            e.Cancel = true;
        }

        private async void AddSubscription()
        {
            if (!hasLoaded) return;

            var form = new SubscriptionWindow(categories) { Owner = this };
            if (form.ShowDialog() != true) return;

            var added = form.Subscription;
            await SaveAsync(
                list => PutInList(list, added),
                () =>
                {
                    added.SubscriptionId = store.AddSubscription(added, currentUserId, form.RequestKey);
                    return true;
                },
                $"Couldn't save {added.Name}.");
        }

        private async void EditSelected()
        {
            if (GetSelected() is not Subscription before) return;

            var form = new SubscriptionWindow(categories, before) { Owner = this };
            if (form.ShowDialog() != true) return;

            var after = form.Subscription;
            await SaveAsync(
                list => ReplaceInList(list, before, after),
                () =>
                {
                    after.SubscriptionId = before.SubscriptionId; // A row just added may only have got its ID now.
                    return store.UpdateSubscription(after, currentUserId);
                },
                $"Couldn't change {before.Name}, so it's back to how it was.");
        }

        private async void CancelSelected()
        {
            if (GetSelected() is not Subscription cancelled) return;

            var saving = SaveAsync(
                list => RemoveFromList(list, cancelled),
                () => store.CancelSubscription(cancelled.SubscriptionId, currentUserId),
                $"Couldn't cancel {cancelled.Name}, so it's back in your list.");
            toast.ShowUndo($"{cancelled.Name} marked as cancelled. Cancel with the company too.",
                () => Restore(cancelled));
            await saving;
        }

        private async void Restore(Subscription cancelled) =>
            await SaveAsync(
                list => PutInList(list, cancelled),
                () => store.RestoreSubscription(cancelled.SubscriptionId, currentUserId),
                $"Couldn't bring back {cancelled.Name}.");

        // Refreshing makes new objects for the same rows, so rows are matched by ID once they have one.
        private static bool IsSame(Subscription a, Subscription b) =>
            ReferenceEquals(a, b) || (a.SubscriptionId != 0 && a.SubscriptionId == b.SubscriptionId);

        private static void PutInList(List<Subscription> list, Subscription item)
        {
            if (!list.Exists(s => IsSame(s, item))) list.Add(item);
        }

        private static void RemoveFromList(List<Subscription> list, Subscription item) =>
            list.RemoveAll(s => IsSame(s, item));

        private static void ReplaceInList(List<Subscription> list, Subscription old, Subscription replacement)
        {
            var index = list.FindIndex(s => IsSame(s, old));
            if (index >= 0) list[index] = replacement;
        }

        private Subscription? GetSelected()
        {
            if (SubscriptionsGrid.SelectedItem is Subscription selected) return selected;

            if (hasLoaded) toast.Show("Pick a subscription first.");
            return null;
        }

        private void OpenCommandMenu()
        {
            if (!hasLoaded) return;

            var commands = new List<MenuCommand> { new("Add subscription", "Ctrl+N", AddSubscription) };
            foreach (var item in SubscriptionsGrid.Items.OfType<Subscription>())
            {
                var isSelected = item == SubscriptionsGrid.SelectedItem;
                commands.Add(new($"Edit {item.Name}", isSelected ? "Ctrl+E" : "", () => SelectAnd(item, EditSelected)));
                commands.Add(new($"Cancel {item.Name}", isSelected ? "Delete" : "", () => SelectAnd(item, CancelSelected)));
            }
            commandMenu.Open(commands);
        }

        private void SelectAnd(Subscription item, Action run)
        {
            SubscriptionsGrid.SelectedItem = SubscriptionsGrid.Items.OfType<Subscription>().FirstOrDefault(s => IsSame(s, item));
            run();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            Action? run = (Keyboard.Modifiers, e.Key) switch
            {
                (ModifierKeys.Control, Key.K) => commandMenu.IsOpen ? commandMenu.Close : OpenCommandMenu,
                _ when commandMenu.IsOpen => null,
                (ModifierKeys.Control, Key.N) => AddSubscription,
                (ModifierKeys.Control, Key.E) => EditSelected,
                (ModifierKeys.None, Key.Delete) => CancelSelected,
                (ModifierKeys.Control, Key.Z) when toast.CanUndo => toast.RunAction,
                _ => null
            };
            if (run is null) return;

            e.Handled = true;
            if (!e.IsRepeat) run(); // Holding a key down counts once.
        }

        private void SubscriptionsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            EditButton.IsEnabled = SubscriptionsGrid.SelectedItem is not null;
            CancelButton.IsEnabled = EditButton.IsEnabled;
        }

        private void AddButton_Click(object sender, RoutedEventArgs e) => AddSubscription();
        private void EditButton_Click(object sender, RoutedEventArgs e) => EditSelected();
        private void CancelButton_Click(object sender, RoutedEventArgs e) => CancelSelected();
        private void MenuButton_Click(object sender, RoutedEventArgs e) => OpenCommandMenu();
    }
}
