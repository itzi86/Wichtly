namespace WichtelApp.Data
{
    public class DrawResult
    {
        public int Id { get; set; }

        public int GroupId { get; set; }
        public Group Group { get; set; }

        public string GiverUserId { get; set; }
        public ApplicationUser GiverUser { get; set; }

        public string ReceiverUserId { get; set; }
        public ApplicationUser ReceiverUser { get; set; }

        public int LastViewedWishId { get; set; }
    }
}
