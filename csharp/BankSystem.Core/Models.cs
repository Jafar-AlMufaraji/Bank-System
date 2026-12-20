namespace BankSystem;

public class Client
{
    public string Account { get; set; } = "";
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public decimal Balance { get; set; }
    public bool Archived { get; set; }
    public byte[] Version { get; set; } = [];
}
public class Movement
{
    public Guid Id { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public string Operation { get; set; } = "";
    public string Account { get; set; } = "";
    public string? Destination { get; set; }
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string Operator { get; set; } = Environment.UserName;
}
public class Rule(string message) : Exception(message);
public static class Rules
{
    public static void Amount(decimal n) { if (n <= 0 || n > 999999999.99m || decimal.Round(n, 2) != n) throw new Rule("Enter a positive amount up to 999,999,999.99 with at most two decimals."); }
    public static void Details(string name, string phone)
    {
        if (name.Trim().Length is < 2 or > 70) throw new Rule("Enter a name with 2 to 70 characters.");
        if (phone.Length is < 7 or > 15 || !phone.All(char.IsAsciiDigit)) throw new Rule("Enter 7 to 15 phone digits.");
    }
}