using System.IO;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Data.Sqlite;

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

        private List<Subscription> currentList = []; // What the user sees, before the payment filter.
        private List<Category> categories = [];
        private string mainCurrency = Currency.Default;
        private ExchangeRates rates = new([], null);
        private string shownData = "";

        private bool hasLoaded;
        private bool isRefreshing;
        private bool refreshAgain;
        private bool closeWhenSaved;
        private bool isDownloadingRates;
        private readonly DispatcherTimer rateRetry = new(); // Runs only after a download failed.

        private const string AllPayments = "All payments";

        public MainWindow(int userId)
        {
            currentUserId = userId;
            InitializeComponent();
            Height = Math.Min(Height, SystemParameters.WorkArea.Height); // Fits small laptop screens.
            MainCurrencyBox.ItemsSource = Currency.All;
            PaymentFilter.ItemsSource = PaymentMethod.All.Prepend(AllPayments).ToList();
            PaymentFilter.SelectedIndex = 0;

            Motion.StartPulse(ListSkeleton);
            Motion.StartPulse(TotalSkeleton);
            Motion.Enter(PageContent, 10, 250);
            Loaded += async (_, _) => await RefreshAsync();
            Activated += async (_, _) => await RefreshAsync();

            rateRetry.Tick += async (_, _) =>
            {
                rateRetry.Stop();
                await UpdateRatesAsync();
            };
            NetworkChange.NetworkAvailabilityChanged += Network_Changed;
            Closed += (_, _) =>
            {
                NetworkChange.NetworkAvailabilityChanged -= Network_Changed;
                rateRetry.Stop();
            };
        }

        // Windows calls this on another thread, so it hands over to the window's own.
        private void Network_Changed(object? sender, NetworkAvailabilityEventArgs e)
        {
            if (e.IsAvailable) Dispatcher.InvokeAsync(RetryRatesSoon);
        }

        // Back online: don't wait for the usual retry, but give the connection a moment to settle.
        private void RetryRatesSoon()
        {
            if (rateRetry.IsEnabled) RetryRatesIn(TimeSpan.FromSeconds(3));
        }

        private void RetryRatesIn(TimeSpan wait)
        {
            rateRetry.Stop();
            rateRetry.Interval = wait;
            rateRetry.Start();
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
                var (newSubscriptions, newCategories, newCurrency, newRates) = await Task.Run(() =>
                    (store.GetSubscriptions(currentUserId), store.GetCategories(),
                     store.GetMainCurrency(currentUserId), store.GetExchangeRates()));

                categories = newCategories; // Ready for the form, so it opens without waiting.
                if (pendingChanges.Count > 0 || refreshAgain) refreshAgain = true; // This data may miss a newer change.
                else
                {
                    savedList = newSubscriptions;
                    mainCurrency = newCurrency;
                    if (newRates.FetchedAtUtc > (rates.FetchedAtUtc ?? DateTime.MinValue)) rates = newRates;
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
            else await UpdateRatesAsync();
        }

        // Downloads rates only when a subscription needs converting and the saved ones are over 12 hours old.
        private async Task UpdateRatesAsync()
        {
            var now = DateTime.UtcNow;
            if (isDownloadingRates || rateRetry.IsEnabled || rates.FetchedAtUtc > now.AddHours(-12)
                || currentList.TrueForAll(s => s.Currency == mainCurrency)) return;

            isDownloadingRates = true;
            try
            {
                var perEuro = await ExchangeRateService.DownloadAsync();
                rates = new ExchangeRates(perEuro, now);
                ShowSubscriptions();
                await Task.Run(() => store.SaveExchangeRates(perEuro, now));
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException || IsDatabaseError(ex))
            {
                RetryRatesIn(TimeSpan.FromMinutes(5)); // Until then, totals use the last rates.
                ShowSubscriptions();
            }
            finally
            {
                isDownloadingRates = false;
            }
        }

        private void ShowSubscriptions()
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var current = savedList.ToList();
            pendingChanges.ForEach(change => change(current));
            var sorted = current.OrderBy(s => s.GetNextCharge(today)).ThenBy(s => s.Name).ToList();
            var filter = PaymentFilter.SelectedItem as string ?? AllPayments;
            currentList = sorted;

            var data = string.Join("\n", sorted.Select(s =>
                $"{s.SubscriptionId}|{s.CategoryId}|{s.CategoryName}|{s.Name}|{s.PriceCents}|{s.CycleMonths}|{s.FirstChargeDate}|{s.WarnDays}|{s.Currency}|{s.PaidWith}"));
            data = $"{today}|{mainCurrency}|{rates.FetchedAtUtc?.Ticks}|{rateRetry.IsEnabled}|{filter}\n{data}";
            if (data == shownData) return;
            var isFirst = shownData == "";
            shownData = data;

            var selected = ChargeList.SelectedItem as Charge;
            var visible = sorted.Where(s => filter == AllPayments || s.PaidWithText == filter).ToList();
            var plan = new ChargePlan(visible, today, rates, mainCurrency);
            var byWeek = new ListCollectionView(plan.Charges);
            byWeek.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Charge.Week)));
            ChargeList.ItemsSource = byWeek;
            ChargeList.SelectedItem = FindCharge(selected?.Subscription, selected?.Date);

            // These sit beside the rows, so they follow the filter. The totals at the top cover everything.
            LeavingText.Text = $"Leaving by {plan.LastDay:MMM d}" + (filter == AllPayments ? "" : $" ({filter})");
            LeavingTotalText.Text = plan.TotalText;

            Title = sorted.Count == 1 ? "Nibble: 1 subscription" : $"Nibble: {sorted.Count} subscriptions";
            EmptyTitle.Text = sorted.Count == 0 ? "No subscriptions yet" : "Nothing here";
            EmptyHint.Text = sorted.Count == 0 ? "Press Add to enter your first one"
                : filter == PaymentMethod.NotSet ? "Every subscription has a payment method"
                : $"No subscriptions are marked as paid with {filter}";
            EmptyMessage.Visibility = visible.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            ChargeList.Visibility = visible.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            ListOptions.Visibility = sorted.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            ListBar.Visibility = ListOptions.Visibility; // Stays when the filter finds nothing, so it can be changed back.
            MainCurrencyBox.SelectedValue = mainCurrency;
            RowActions.Visibility = ChargeList.Visibility;

            ShowTotals(sorted);

            if (isFirst) HideSkeletons();
        }

        // Totals always cover every subscription, whatever the filter shows.
        private void ShowTotals(List<Subscription> all)
        {
            CategoryTotalsList.ItemsSource = GroupTotal.From(all, s => s.CategoryName, rates, mainCurrency);
            var monthly = all.Sum(s => rates.Convert(s.MonthlyCents, s.Currency, mainCurrency) ?? 0);
            MonthlyTotalText.Text = Money.FormatWhole(monthly, mainCurrency);
            var yearly = all.Sum(s => rates.Convert(s.YearlyCents, s.Currency, mainCurrency) ?? 0);
            YearlyTotalText.Text = $"{Money.FormatWhole(yearly, mainCurrency)} a year";

            PaymentTotalsList.ItemsSource = GroupTotal.From(all, s => s.PaidWithText, rates, mainCurrency);

            var missing = all.Where(s => rates.Convert(s.PriceCents, s.Currency, mainCurrency) is null).Select(s => s.Name).ToList();
            RatesText.Text = missing.Count > 0
                ? $"Not counted, no exchange rate yet: {string.Join(", ", missing)}"
                : (rateRetry.IsEnabled ? "Can't get new rates, using the ones from" : "Converted at rates from")
                    + $" {rates.FetchedAtUtc?.ToLocalTime():MMM d}";
            RatesText.Visibility = all.Exists(s => s.Currency != mainCurrency) ? Visibility.Visible : Visibility.Collapsed;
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
        private async Task<bool> SaveAsync(Action<List<Subscription>> change, Func<bool> save, string failure)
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

            if (pendingChanges.Count > 0) return isSaved;
            if (closeWhenSaved) Close();
            else await RefreshAsync();
            return isSaved;
        }

        private static bool IsDatabaseError(Exception ex) =>
            ex is SqliteException or IOException or UnauthorizedAccessException;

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

            var form = new SubscriptionWindow(categories, mainCurrency) { Owner = this };
            if (form.ShowDialog() != true) return;

            var added = form.Subscription;
            if (added.PaidWithText != PaymentFilter.SelectedItem as string) PaymentFilter.SelectedIndex = 0; // So it shows.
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

            var form = new SubscriptionWindow(categories, mainCurrency, before) { Owner = this };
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
            var reminder = cancelled.PaidWith == PaymentMethod.PayPal
                ? "Stop its PayPal payments too." : "Cancel with the company too.";
            toast.ShowUndo($"{cancelled.Name} marked as cancelled. {reminder}",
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

        // The same day if it's still there, otherwise the subscription's first charge.
        private Charge? FindCharge(Subscription? item, DateOnly? date = null)
        {
            if (item is null) return null;

            var charges = ChargeList.Items.OfType<Charge>().Where(c => IsSame(c.Subscription, item)).ToList();
            return charges.Find(c => c.Date == date) ?? charges.FirstOrDefault();
        }

        private Subscription? GetSelected()
        {
            if (ChargeList.SelectedItem is Charge selected) return selected.Subscription;

            if (hasLoaded) toast.Show("Pick a subscription first.");
            return null;
        }

        private void OpenCommandMenu()
        {
            if (!hasLoaded) return;

            var commands = new List<MenuCommand> { new("Add subscription", "Ctrl+N", AddSubscription) };
            if (currentList.Count > 0)
            {
                commands.Add(new("Show PayPal only", "", () => PaymentFilter.SelectedItem = PaymentMethod.PayPal));
                commands.Add(new("Show all payments", "", () => PaymentFilter.SelectedIndex = 0));
            }
            foreach (var item in currentList)
            {
                var isSelected = item == (ChargeList.SelectedItem as Charge)?.Subscription;
                commands.Add(new($"Edit {item.Name}", isSelected ? "Ctrl+E" : "", () => SelectAnd(item, EditSelected)));
                commands.Add(new($"Cancel {item.Name}", isSelected ? "Delete" : "", () => SelectAnd(item, CancelSelected)));
            }
            commandMenu.Open(commands);
        }

        private void SelectAnd(Subscription item, Action run)
        {
            if (FindCharge(item) is null) PaymentFilter.SelectedIndex = 0;
            ChargeList.SelectedItem = FindCharge(item);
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

        private void ChargeList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            EditButton.IsEnabled = ChargeList.SelectedItem is not null;
            CancelButton.IsEnabled = EditButton.IsEnabled;
        }

        private void PaymentFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (hasLoaded) ShowSubscriptions();
        }

        private async void MainCurrencyBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!hasLoaded || MainCurrencyBox.SelectedValue is not string chosen || chosen == mainCurrency) return;

            var before = mainCurrency;
            mainCurrency = chosen;
            var isSaved = await SaveAsync(_ => { }, () => store.SetMainCurrency(currentUserId, chosen),
                "Couldn't change your main currency.");
            if (isSaved || mainCurrency != chosen) return;

            mainCurrency = before;
            ShowSubscriptions();
        }

        private void AddButton_Click(object sender, RoutedEventArgs e) => AddSubscription();
        private void EditButton_Click(object sender, RoutedEventArgs e) => EditSelected();
        private void CancelButton_Click(object sender, RoutedEventArgs e) => CancelSelected();
        private void MenuButton_Click(object sender, RoutedEventArgs e) => OpenCommandMenu();
    }
}
