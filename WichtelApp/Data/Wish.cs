namespace WichtelApp.Data
{
    using System.ComponentModel.DataAnnotations;

    namespace WichtelApp.Data
    {
        public class Wish
        {
            public int WishId { get; set; }

            [Required]
            public string Title { get; set; }

            public string? Link { get; set; }

            public decimal? Price { get; set; }

            public string UserId { get; set; }
            public ApplicationUser User { get; set; }
        }
    }
}