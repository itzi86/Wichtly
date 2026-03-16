using Microsoft.AspNetCore.Identity;

namespace WichtelApp.Data
{
    public class ApplicationUser : IdentityUser
    {
        public string? FirstName { get; set; }

        public string? LastName { get; set; }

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