namespace WichtelApp.Data;

public class DrawArchive
{
    public Guid Id { get; set; } = Guid.NewGuid();
    // Snapshot identifiers deliberately have no foreign keys to live groups or users.
    public int GroupId { get; set; }
    public string GroupName { get; set; } = "";
    public DateOnly? RoundDate { get; set; }
    public DateTime CapturedAtUtc { get; set; }
    public bool ImportedFromExistingDraw { get; set; }
    public List<DrawArchiveEntry> Entries { get; set; } = new();
}

public class DrawArchiveEntry
{
    public int Id { get; set; }
    public Guid DrawArchiveId { get; set; }
    public string GiverUserId { get; set; } = "";
    public string ReceiverUserId { get; set; } = "";
    public string GiverName { get; set; } = "";
    public string ReceiverName { get; set; } = "";
}
