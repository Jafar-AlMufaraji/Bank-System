# Bank System 2.0 · Local preview

This Windows Forms application uses Microsoft SQL Server and Windows integrated authentication. It is a training project with fictional records. It does not provide separate staff credentials, role management or production security controls.

## Start

Open Bank-System.slnx in Visual Studio Community 2026 with .NET 11 and the desktop development workload. Set BankSystem.UI as the startup project and press F5. Select **Sign in with Windows** to connect using the current Windows session. Sign out returns to the welcome screen. It does not lock Windows.

The default server is the local default SQL Server instance (.) and the database is BankSystemV2. Set the BANKSYSTEM_SERVER environment variable before launching to select another instance. Use a dedicated instance or database. The first connection needs permission to create the database if it does not already exist. The application creates its schema using EF Core EnsureCreated. No SQL password is embedded.

Five fictional clients start with a combined balance of $21,950. Their names, numbers and opening balances mirror the sample records of the console version. The app does not import personal files or client PINs. The original C++ edition remains independent.

## Use

- Search clients by account, name or phone. Double-click a client to edit their details. Delete archives a zero-balance account and preserves transaction history.
- Choose Deposit, Withdraw or Transfer. Enter a positive USD amount with at most two decimal places and check the confirmation before continuing.
- History shows receipts. Reports exports an Excel workbook with clients and movements or a PDF of account balances. Exports include names and phone numbers.
- The workspace starts collapsed. Use the top sidebar button to expand or collapse navigation, or to open the menu in narrow windows. The narrow layout hides the phone column. Open Edit to see the phone number.

## Checks

Run these from the csharp directory with access to the local training database. The integration test rolls back its temporary records. UI checks use the five sample accounts and write local screenshots and reports.

~~~powershell
dotnet test Bank-System.slnx -c Release
dotnet run --project BankSystem.UI -c Release -- --check ../artifacts/bank-ui
~~~

The self-contained Windows x64 build includes the .NET runtime. SQL Server is a separate dependency.
