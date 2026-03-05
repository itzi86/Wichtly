using Microsoft.AspNetCore.Identity;

namespace WichtelApp.Data
{
    public class Wish
    {
        public int Id { get; set; }

        public string UserId { get; set; }
        public IdentityUser User { get; set; }

        public string Title { get; set; }
        public string Link { get; set; }
        public decimal? Price { get; set; }
    }
}