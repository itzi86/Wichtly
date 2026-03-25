namespace WichtelApp.Services
{
    using global::WichtelApp.Data;
    using global::WichtelApp.Data.WichtelApp.Data;
    using Microsoft.EntityFrameworkCore;

    namespace WichtelApp.Services
    {
        public class LoginHistoryService
        {
            private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;

            public LoginHistoryService(IDbContextFactory<ApplicationDbContext> dbFactory)
            {
                _dbFactory = dbFactory;
            }

            public async Task<List<LoginHistory>> GetRecentLoginsAsync(int count = 50)
            {
                using var db = await _dbFactory.CreateDbContextAsync();

                return await db.LoginHistories
                    .Include(l => l.User) // 🔥 wichtig!
                    .OrderByDescending(l => l.LoginAt)
                    .Take(count)
                    .ToListAsync();
            }
        }
    }
}
