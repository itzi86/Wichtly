using System.Collections.Generic;

namespace WichtelApp.Data
{
    public class Group
    {
        public int GroupId { get; set; }
        public DateOnly? EndDate { get; set; }
        public bool AvoidPreviousDraw { get; set; }
        public bool ChatEnabled { get; set; }
        public string Name { get; set; }
        public decimal? Budget { get; set; }

        public string CreatedByUserId { get; set; }
        public ApplicationUser CreatedByUser { get; set; }

        public ICollection<GroupMember> Members { get; set; }
        public ICollection<DrawResult> DrawResults { get; set; }
        public ICollection<Wish> Wishes { get; set; } = new List<Wish>();
        public string InviteCode { get; set; }
    }
}
