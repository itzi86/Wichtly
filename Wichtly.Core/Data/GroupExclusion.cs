namespace WichtelApp.Data;

public class GroupExclusion
{
    public int GroupId { get; set; }
    public string FirstUserId { get; set; } = "";
    public string SecondUserId { get; set; } = "";
    public bool IsPreviousDraw { get; set; }
}
