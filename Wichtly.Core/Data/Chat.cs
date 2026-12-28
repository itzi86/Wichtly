namespace WichtelApp.Data;

public class ChatThread
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int DrawResultId { get; set; }
    public int GroupId { get; set; }
    public Group Group { get; set; } = null!;
    public string GiverUserId { get; set; } = "";
    public string ReceiverUserId { get; set; } = "";
    public DateOnly? RoundDate { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public long GiverReadId { get; set; }
    public long ReceiverReadId { get; set; }
    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}

public class ChatMessage
{
    public long Id { get; set; }
    public Guid ThreadId { get; set; }
    public ChatThread Thread { get; set; } = null!;
    public bool FromGiver { get; set; }
    public string Body { get; set; } = "";
    public DateTime SentAtUtc { get; set; }
}
