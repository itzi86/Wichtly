using System.Collections.Generic;

namespace WichtelApp.Data
{
    public class Group
    {
        public int GroupId { get; set; }
        public string Name { get; set; }
        public decimal? Budget { get; set; }

        public string CreatedByUserId { get; set; }
        public ApplicationUser CreatedByUser { get; set; }

        public ICollection<GroupMember> Members { get; set; }
        public ICollection<DrawResult> DrawResults { get; set; }
        public string InviteCode { get; set; }
    }
}