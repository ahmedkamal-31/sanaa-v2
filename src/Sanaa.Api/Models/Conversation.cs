namespace Sanaa.Api.Models;

public class Conversation
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public ApplicationUser Customer { get; set; } = null!;
    public int CraftsmanProfileId { get; set; }
    public CraftsmanProfile CraftsmanProfile { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastMessageAt { get; set; }
    public ICollection<Message> Messages { get; set; } = new List<Message>();
}

public class Message
{
    public int Id { get; set; }
    public int ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;
    public int SenderId { get; set; }
    public ApplicationUser Sender { get; set; } = null!;
    public string Content { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
