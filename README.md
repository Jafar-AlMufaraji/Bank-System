# Bank System

**v1.0.1 · Five sample clients · C++ console application for Windows**

Manage client records, process deposits and withdrawals, and view the combined balance of all accounts. Changes are saved locally between sessions.

**[Download for Windows x64](https://github.com/Jafar-AlMufaraji/Bank-System/releases/download/v1.0.1/Bank-System-v1.0.1-win-x64.zip)** · [Release notes](https://github.com/Jafar-AlMufaraji/Bank-System/releases/tag/v1.0.1) · [Source code](cpp/Bank%20System.cpp)

## Get started

Extract the full ZIP into a new writable folder. Open **Bank-System.exe** from that folder and keep **Clients.txt** beside it. The unsigned executable includes the C++ runtime. If you launch it from a terminal, first change to the extracted folder.

| Main menu | Action |
| --- | --- |
| 1 | List all clients |
| 2 | Add a client |
| 3 | Delete a client |
| 4 | Update a client record |
| 5 | Find a client by account number |
| 6 | Deposit, withdraw or view total balances |
| 7 | Exit |

## Try a transaction

The download includes five fictional clients. No sign-in is required.

| Account | Client | Starting balance |
| --- | --- | ---: |
| 100001 | Adam Kareem | 1,000 |
| 100002 | Sara Ali | 2,500 |
| 100003 | Omar Sami | 750 |
| 100004 | Noor Hassan | 5,200 |
| 100005 | Zaid Karim | 12,500 |

1. Choose **6** for transactions, then **1** to deposit.
2. Enter account **100001**, deposit **250** and confirm with **Y**. The balance becomes **1,250**.
3. Return to the transactions menu and choose **2** to withdraw **50**. Confirm to bring the balance to **1,200**.
4. Restart the program and use **5** on the main menu to check the saved balance.

## Build with Visual Studio

1. Install Visual Studio Community 2026 with Desktop development with C++, the v145 toolset and a Windows SDK.
2. For a fresh dataset, copy [Clients.example.txt](cpp/Clients.example.txt) to `cpp/Clients.txt`. Keep an existing data file if you want to retain its balances.
3. Open [Bank System.sln](cpp/Bank%20System.sln), select **Release** and **x64**, then press **Ctrl+F5**.

## Scope and limitations

This educational project stores client information and PINs in plain text. Use fictional data only. Enter positive numeric amounts and avoid editing the data file manually. The application expects five fields per line separated by `#//#`.

The first release preserves the original source. MSVC reports a narrowing conversion in the text parser and missing return values on some paths in the delete, update and transaction functions.
