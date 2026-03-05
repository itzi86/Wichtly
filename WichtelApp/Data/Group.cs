using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR.Protocol;
using System.Collections.Generic;

namespace WichtelApp.Data
{
    public class Group
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal? Budget { get; set; }

        public string CreatedByUserId { get; set; }
        public IdentityUser CreatedByUser { get; set; }

        public ICollection<GroupMember> Members { get; set; }
        public ICollection<DrawResult> DrawResults { get; set; }
    }
}