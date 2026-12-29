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

## Building it yourself

You only need the [.NET 10 SDK](https://dotnet.microsoft.com/download) or a newer one. In the project folder, run:

```powershell
dotnet publish -p:PublishProfile=Nibble
```

This makes `dist\Nibble.exe`.

## Good to know

- Exchange rates come from [Frankfurter](https://frankfurter.dev). Nibble always asks for the same list, so nothing about you is sent.
- Converted totals are estimates. Your bank or PayPal uses its own rates.
