<picture>
  <source media="(prefers-color-scheme: dark)" srcset="Branding/nibble-logo-white.svg">
  <img src="Branding/nibble-logo-green.svg" alt="Nibble" width="220">
</picture>

See every charge before it lands. Nibble is a Windows app that lists your subscriptions, shows what will leave your account each week, and warns you before each charge.

It's one file, `Nibble.exe`. There's nothing else to install.

![Nibble's main window: a typical month's total at the top, then each charge listed week by week](Screenshots/weeks.png)

## What it does

- Shows the next five weeks of charges, with a total for each week
- Adds up what you pay in a typical month and in a year
- Handles 24 currencies and converts totals to the one you choose
- Tracks how you pay (PayPal, card, bank or other) and filters by it
- Gives each person their own list and sign-in

Nibble doesn't connect to your bank or PayPal. Marking a subscription as cancelled doesn't cancel it with the company.

## A closer look

**See only what PayPal takes.** Pick a way of paying, and the weeks and their totals follow.

![The list showing only the charges paid with PayPal](Screenshots/paypal.png)

**Add or change a subscription.** Each one keeps its own currency, how it's paid, and how early to warn you.

<img src="Screenshots/edit.png" alt="The form for changing a subscription" width="424">

The subscriptions in these pictures are made up.

## Using it

1. Download `Nibble.exe` from the [latest release](https://github.com/ngcmnhtr/Nibble/releases/latest).
2. Put it anywhere you like and double-click it. It needs 64-bit Windows 10 or 11.
3. Choose **New here?** to create an account. Passwords need at least 8 characters.

Windows may say it doesn't recognise the app, because it isn't signed. If you trust where you got it, choose **More info**, then **Run anyway**.

## Your data

Everything is in one folder on your PC. To open it, press **Win+R** and enter `%LOCALAPPDATA%\Nibble`.

- **To back up**, close Nibble and copy `Nibble.db` somewhere safe.
- **To move to another PC**, copy `Nibble.db` into the same folder there.
- **To update Nibble**, replace `Nibble.exe` with the one from the latest release. Your data stays.

Passwords are never stored, only a salted hash of each one. The rest of the file isn't encrypted, so anyone who can open your Windows account can read it.

## Shortcuts

| Keys | What they do |
|---|---|
| Ctrl+N | Add a subscription |
| Ctrl+E | Edit the selected one |
| Delete | Mark the selected one as cancelled |
| Ctrl+Z | Undo a cancellation while its message is showing |
| Ctrl+K | Search all commands |

## If something goes wrong

- **"Couldn't open Nibble's data file"**: close anything else that is using the file, then try again.
- **"Couldn't sign in"**: after 5 wrong passwords, an account is locked for 15 minutes.
- **"Can't get new rates"**: you're offline or the rate service is down. Nibble uses the last rates it got and tries again by itself.

## How it's built

Nibble is written in C# with WPF on .NET 10. It keeps its data in SQLite and is tested with xUnit.

| Folder | What's in it |
|---|---|
| `Windows` | The main, sign-in and add/edit windows |
| `Controls` | The command menu, the undo message, and shared styles and animations |
| `Models` | Charge dates, weekly plans, currencies and rounding |
| `Data` | All the SQL, sign-in and exchange rates |
| `Nibble.Tests` | The tests |

Some decisions behind it:

- **SQLite instead of SQL Server.** The first version needed a database server installed. A personal list on one PC doesn't, so the data moved into one file and the app became one download.
- **Changes show before they're saved.** Each change is drawn on top of the last saved list and saved in the background. If saving fails, it drops out again and Nibble offers to retry. Every new subscription carries a key, so a retry can't add it twice.
- **Rounded totals still add up.** Prices are stored as whole hundredths. The weekly totals are rounded together, so they always match the total above them.
- **Dates count from the first charge.** A subscription that starts on January 31 is charged on February 28, then on March 31 again.
- **Sign-in is careful.** Passwords are hashed with PBKDF2 and their own salt, five wrong tries lock an account for 15 minutes, and every subscription query checks who owns it.

The tests cover dates, money, sign-in and saving. One saves 200 subscriptions while other threads keep reading, because saves sometimes failed that way while SQLite was being added.

## Building it yourself

You only need the [.NET 10 SDK](https://dotnet.microsoft.com/download) on Windows. In the project folder, run the tests with:

```powershell
dotnet test
```

To make `dist\Nibble.exe`:

```powershell
dotnet publish Nibble.csproj -p:PublishProfile=Nibble
```

## Good to know

- Exchange rates come from [Frankfurter](https://frankfurter.dev). Nibble always asks for the same list, so nothing about you is sent.
- Converted totals are estimates. Your bank or PayPal uses its own rates.

## Licence

Nibble is free to use, change and share under the [MIT licence](LICENSE).
