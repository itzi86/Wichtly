using Microsoft.AspNetCore.Identity;
using System.Collections.Generic;
using WichtelApp.Data.WichtelApp.Data;

namespace WichtelApp.Data
{
    public class ApplicationUser : IdentityUser
    {
        public string? FullName { get; set; }

        public string? Street { get; set; }

        public string? City { get; set; }

        public string? PostalCode { get; set; }

        public string? Country { get; set; }

        public ICollection<Group> CreatedGroups { get; set; }
        public ICollection<GroupMember> GroupMemberships { get; set; }
        public ICollection<DrawResult> GivenDraws { get; set; }
        public ICollection<DrawResult> ReceivedDraws { get; set; }
        public ICollection<Wish> Wishes { get; set; }
    }
}