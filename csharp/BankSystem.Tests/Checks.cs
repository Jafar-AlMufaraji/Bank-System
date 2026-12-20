using Xunit;
using Microsoft.EntityFrameworkCore;
namespace BankSystem;

public class Checks
{
    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1.555)]
    [InlineData(1000000000)]
    public void RejectAmounts(double amount) => Assert.Throws<Rule>(() => Rules.Amount((decimal)amount));
    [Fact] public void RejectPhone() => Assert.Throws<Rule>(() => Rules.Details("Test", "abc"));
    [Fact]
    public void LedgerRoundTrip()
    {
        using var db = new BankDb(); db.Initialize();
        using var transaction = db.Database.BeginTransaction();
        var b = new Banking(db);
        var ids = Enumerable.Range(800000, 99999).Select(x => x.ToString()).Except(db.Clients.Select(x => x.Account).ToArray()).Take(2).ToArray();
        string a = ids[0], z = ids[1];
        b.Add(a, "Test Person", "0000000000", 100); b.Add(z, "Test Two", "0000000000", 0);
        Assert.Throws<Rule>(() => b.Add(a, "Test Repeat", "0000000000", 0));
        Client Find(string id) => b.Clients().Single(x => x.Account == id);
        var before = Find(a); b.Edit(before, "Updated Name", before.Phone);
        Assert.Throws<Rule>(() => b.Edit(before, "Stale edit", before.Phone));
        Assert.Equal("Updated Name", Find(a).Name);
        b.Post(Guid.NewGuid(), "Deposit", a, 15.25m);
        b.Post(Guid.NewGuid(), "Withdraw", a, 5.25m);
        Assert.Throws<Rule>(() => b.Post(Guid.NewGuid(), "Transfer", a, 120, z));
        Assert.Throws<Rule>(() => b.Post(Guid.NewGuid(), "Transfer", a, 1, a));
        var key = Guid.NewGuid(); b.Post(key, "Transfer", a, 110, z);
        Assert.Throws<Rule>(() => b.Post(key, "Transfer", a, 110, z));
        Assert.Equal(110, Find(z).Balance); Assert.Equal(0, Find(a).Balance);
        Assert.Throws<Rule>(() => b.Edit(Find(z), "Test Two", "0000000000", true));
        b.Edit(Find(a), "Updated Name", "0000000000", true);
        Assert.DoesNotContain(b.Clients(), x => x.Account == a);
        Assert.Contains(b.History(), x => x.Id == key && x.Destination == z);
        transaction.Rollback();
    }
}