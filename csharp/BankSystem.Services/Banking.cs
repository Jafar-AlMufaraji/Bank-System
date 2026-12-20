using Microsoft.EntityFrameworkCore;
namespace BankSystem;

public class Banking(BankDb db)
{
    public List<Client> Clients() => db.Clients.AsNoTracking().Where(x => !x.Archived).OrderBy(x => x.Account).ToList();
    public List<Movement> History() => db.Movements.AsNoTracking().OrderByDescending(x => x.CreatedUtc).ToList();
    Client Get(string account) => db.Clients.SingleOrDefault(x => x.Account == account && !x.Archived) ?? throw new Rule("Account not found.");
    void Save()
    {
        try { db.SaveChanges(); }
        catch (DbUpdateConcurrencyException) { throw new Rule("The account has changed. Reload it before continuing."); }
        catch (DbUpdateException) { throw new Rule("Save failed. Refresh the list and check for duplicate records."); }
        finally { db.ChangeTracker.Clear(); }
    }
    public void Add(string id, string name, string phone, decimal opening)
    {
        Rules.Details(name, phone);
        if (id.Length != 6 || !id.All(char.IsAsciiDigit)) throw new Rule("Enter a six-digit account number.");
        if (opening != 0) Rules.Amount(opening);
        if (db.Clients.Any(x => x.Account == id)) throw new Rule("This account number is already in use.");
        db.Clients.Add(new Client { Account = id, Name = name.Trim(), Phone = phone, Balance = opening });
        if (opening > 0) db.Movements.Add(new Movement { Id = Guid.NewGuid(), Operation = "Opening", Account = id, Amount = opening, BalanceAfter = opening });
        Save();
    }
    public void Edit(Client original, string name, string phone, bool archive = false)
    {
        db.ChangeTracker.Clear();
        Rules.Details(name, phone);
        var c = Get(original.Account);
        if (!original.Version.SequenceEqual(c.Version)) throw new Rule("Account changed. Refresh before editing.");
        if (archive && c.Balance != 0) throw new Rule("Only zero-balance accounts can be archived.");
        c.Name = name.Trim(); c.Phone = phone; c.Archived = archive; Save();
    }
    public Movement Post(Guid request, string kind, string account, decimal amount, string? to = null)
    {
        db.ChangeTracker.Clear(); Rules.Amount(amount);
        if (request == Guid.Empty || db.Movements.Any(x => x.Id == request)) throw new Rule("This transaction has already been submitted.");
        if (kind is not ("Transfer" or "Deposit" or "Withdraw")) throw new Rule("Select a transaction.");
        var c = Get(account);
        if (kind != "Deposit" && amount > c.Balance) throw new Rule("Insufficient funds.");
        if (kind == "Transfer")
        {
            if (account == to) throw new Rule("Select two different accounts.");
            var dest = Get(to ?? ""); dest.Balance += amount;
        }
        c.Balance += kind == "Deposit" ? amount : -amount;
        var m = new Movement { Id = request, Account = account, Destination = kind == "Transfer" ? to : null, Operation = kind, Amount = amount, BalanceAfter = c.Balance };
        db.Movements.Add(m);
        // EF Core commits the balance changes and receipt together, using row versions.
        Save(); return m;
    }
}