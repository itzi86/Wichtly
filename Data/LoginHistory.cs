namespace WichtelApp.Data
{
    using System;

    namespace WichtelApp.Data
    {
        public class LoginHistory
        {
            public int Id { get; set; }

            public string UserId { get; set; }
            public ApplicationUser User { get; set; }

            public DateTime LoginAt { get; set; }

            public string? IpAddress { get; set; }
        }
    }
}
