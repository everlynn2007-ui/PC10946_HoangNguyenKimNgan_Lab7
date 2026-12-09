namespace GameApi.Models;

public class Account
{
    public int Id { get; set; }

    public string Username { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string AccountCode { get; set; } = string.Empty;

    public int Balance { get; set; }

    public int RoleId { get; set; }

    public Role? Role { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Character> Characters { get; set; } = new List<Character>();

    public ICollection<TopupOrder> TopupOrders { get; set; } = new List<TopupOrder>();

    public ICollection<TopupOrder> ProcessedTopupOrders { get; set; } = new List<TopupOrder>();
}
