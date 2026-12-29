<picture>
  <source media="(prefers-color-scheme: dark)" srcset="Branding/nibble-logo-white.svg">
  <img src="Branding/nibble-logo-green.svg" alt="Nibble" width="220">
</picture>

See every charge before it lands. Nibble is a Windows app that lists your subscriptions, shows what will leave your account each week, and warns you before each charge.

## What it does

- Shows the next five weeks of charges, with a total for each week
- Adds up what you pay in a typical month and in a year
- Handles 24 currencies and converts totals to the one you choose
- Tracks how you pay (PayPal, card, bank or other) and filters by it
- Keeps each person's list behind their own account

Nibble doesn't connect to your bank or PayPal. Marking a subscription as cancelled doesn't cancel it with the company.

## What you need

- Windows 10 or 11
- [Visual Studio 2026](https://visualstudio.microsoft.com/) with the **.NET desktop development** workload, which includes the .NET 10 SDK
- [SQL Server Express](https://www.microsoft.com/sql-server/sql-server-downloads)
- [SQL Server Management Studio](https://learn.microsoft.com/ssms/install/install)

## Set it up

1. Download or clone this repository.
2. In Management Studio, connect to `.\SQLEXPRESS`. If it complains about the certificate, tick **Trust server certificate**.
3. Open `Database.sql` and press **Execute**. This creates the `Nibble` database.
4. Open `Nibble.slnx` in Visual Studio and press **F5**.
5. Choose **New here?** to create an account. Passwords need at least 8 characters.

### If your server has another name

Nibble looks for `.\SQLEXPRESS`. To use a different server, run this in PowerShell with your own server name, then restart Visual Studio:

```powershell
setx NIBBLE_SERVER "YOUR-PC\YOURSERVER"
```

## Updating

After downloading a newer version, run `Database.sql` again. It adds what's missing and keeps your data.

## Shortcuts

| Keys | What they do |
|---|---|
| Ctrl+N | Add a subscription |
| Ctrl+E | Edit the selected one |
| Delete | Mark the selected one as cancelled |
| Ctrl+Z | Undo a cancellation while its message is showing |
| Ctrl+K | Search all commands |

## If something goes wrong

- **"Couldn't open the Nibble database"**: check that SQL Server is running, that you ran `Database.sql`, and that the server name is right.
- **"Couldn't sign in"**: after 5 wrong passwords, an account is locked for 15 minutes.
- **"Can't get new rates"**: you're offline or the rate service is down. Nibble uses the last rates it got and tries again by itself.

## Good to know

- Passwords are never stored, only a salted hash of each one.
- Exchange rates come from [Frankfurter](https://frankfurter.dev). Nibble always asks for the same list, so nothing about you is sent.
- Converted totals are estimates. Your bank or PayPal uses its own rates.
