using Microsoft.AspNetCore.Identity;

namespace WichtelApp.Data
{
    public class DrawResult
    {
        public int Id { get; set; }

        public int GroupId { get; set; }
        public Group Group { get; set; }

        public string GiverUserId { get; set; }
        public IdentityUser GiverUser { get; set; }

        public string ReceiverUserId { get; set; }
        public IdentityUser ReceiverUser { get; set; }
    }
}