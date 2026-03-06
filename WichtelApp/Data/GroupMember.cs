using WichtelApp.Data;

public class GroupMember
{
    public int Id { get; set; }

    public int GroupId { get; set; }
    public Group Group { get; set; }

    public string UserId { get; set; }
    public ApplicationUser User { get; set; }

    public string? RealName { get; set; }

    public string? Street { get; set; }

    public string? City { get; set; }

    public string? PostalCode { get; set; }

    public string? Country { get; set; }
}