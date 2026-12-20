<div align="center">

# Bank System

**[C# · Windows Forms](csharp/) &nbsp; · &nbsp; [C++ · Console](cpp/)**

Manage fictional clients, transfer funds and review transaction history in the Windows desktop application.

**[Download v2.0.1 for Windows x64](https://github.com/Jafar-AlMufaraji/Bank-System/releases/download/v2.0.1/Bank-System-v2.0.1-win-x64.exe)** · [SQL Server setup](#sql-server-setup) · [C++ edition](https://github.com/Jafar-AlMufaraji/Bank-System/releases/tag/v1.0.2)

**Microsoft SQL Server is required.** The download includes the .NET runtime.

<img src="docs/images/dashboard.png" width="880" alt="Light dashboard displaying the five starting clients, balances and transaction shortcuts.">

</div>

## SQL Server setup

1. Start a local Microsoft SQL Server instance. The app uses the default instance (`.`) unless you set `BANKSYSTEM_SERVER`.
2. Run the unsigned executable and select **Sign in with Windows**. The app connects with your current Windows identity. First use requires permission to create the database and its tables.
3. Use a dedicated training environment. The app creates **BankSystemV2** if missing and adds five fictional clients to an empty client table. The starting total is **$21,950.00**.

For a named instance such as SQL Express, run these commands from the download folder in PowerShell.

~~~powershell
$env:BANKSYSTEM_SERVER = '.\SQLEXPRESS'
& '.\Bank-System-v2.0.1-win-x64.exe'
~~~

## Try a transfer

1. Open **Clients** and search for `100001` or `Adam Kareem`.
2. Open **Transactions**, choose **Transfer**, and move $100 from account 100001 to 100002. Review both account numbers before confirming.
3. On a fresh database the balances become $900 and $2,600. The combined balance stays at $21,950. Open **History** to view the receipt.

## Workspace

- **Clients** supports search by name, account number or phone. Archive zero-balance clients while retaining their transaction history.
- **Transactions** records deposits, withdrawals and transfers. SQL Server row versions detect conflicting changes.
- **Reports** exports balances to PDF and client records and transaction history to Excel.
- **Display** switches between light and dark themes. The workspace starts collapsed. Use the top sidebar button to expand or collapse it. In narrow windows, the same button opens the navigation menu.

<details>
<summary>Compact dashboard in dark mode</summary>

<img src="docs/images/compact.png" width="550" alt="Dark dashboard with compact navigation and a narrower account table.">

</details>

## Editions

| Edition | Windows x64 | Source |
| --- | --- | --- |
| [v2.0.1](https://github.com/Jafar-AlMufaraji/Bank-System/releases/tag/v2.0.1) · C# Windows Forms and SQL Server | [Desktop EXE](https://github.com/Jafar-AlMufaraji/Bank-System/releases/download/v2.0.1/Bank-System-v2.0.1-win-x64.exe) | [Visual Studio solution](csharp/Bank-System.slnx) · [Build and test guide](csharp/) |
| [v1.0.2](https://github.com/Jafar-AlMufaraji/Bank-System/releases/tag/v1.0.2) · C++ console and text files | [Console EXE](https://github.com/Jafar-AlMufaraji/Bank-System/releases/download/v1.0.2/Bank-System-v1.0.2-win-x64.exe) | [C++ project](cpp/) · [Original guide](https://github.com/Jafar-AlMufaraji/Bank-System/blob/v1.0.2/README.md) |

The editions store their data separately. The desktop app does not import the console data file.

## Intended use

This is an educational simulation. Use fictional records only. Windows authentication controls the SQL connection. The application has no separate staff passwords or role management. Exported reports contain client details.
