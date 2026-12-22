using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WichtelApp.Components;
using WichtelApp.Components.Account;
using WichtelApp.Data;
using WichtelApp.Services;
using WichtelApp.Services.WichtelApp.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityUserAccessor>();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();
builder.Services.AddScoped<GroupService>();
builder.Services.AddScoped<DrawService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<UserContextService>();
builder.Services.AddScoped<LoginHistoryService>();
builder.Services.AddAuthorizationCore();

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = IdentityConstants.ApplicationScheme;
    options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
})
.AddIdentityCookies();

// Connection String SQLite
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

connectionString =
//"Host=dpg-d6ovac95pdvs739o19og-a.frankfurt-postgres.render.com;Port=5432;Database=wichtly_db;Username=wichtly_db_user;Password=NYxZGfyI5JOiQkd5HVuJVsQ1xfKs8jT5;Ssl Mode=Require";>
//"Host=localhost;Port=5432;Database=wichtly;Username=wichtly_db_user;Password=WichtlyLocal123!";
"Host=dpg-dcl46v59fdbs73bu3q4g-a.frankfurt-postgres.render.com;Port=5432;Database=wichtlydb;Username=wichtlydb_user;Password=JMjapBZMdKRlQ5LBPzfuyunzWmD6sdUb;SSL Mode=Require;Trust Server Certificate=true";


connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

connectionString =
    "Host=localhost;Port=5432;Database=wichtly;Username=wichtly_db_user;Password=WichtlyLocal123!";

Console.WriteLine("ConnectionString:");
Console.WriteLine(connectionString);

Console.WriteLine("ConnectionString: " + connectionString);

// DbContext
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// IdentityCore für ApplicationUser
builder.Services.AddIdentityCore<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()   // 👈 wichtig
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

var app = builder.Build();



// Admin Seeding
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

    string adminRole = "Admin";
    string adminEmail = "neueradmin@wichtly.com";
    string adminPassword = "DeinNeuesPasswort123!";

    // Rolle erstellen, falls nicht vorhanden
    if (!await roleManager.RoleExistsAsync(adminRole))
    {
        await roleManager.CreateAsync(new IdentityRole(adminRole));
    }

    // Benutzer prüfen
    var adminUser = await userManager.FindByEmailAsync(adminEmail);

    if (adminUser == null)
    {
        adminUser = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(adminUser, adminPassword);

        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(adminUser, adminRole);
        }
        else
        {
            throw new Exception(string.Join(", ", result.Errors.Select(e => e.Description)));
        }
    }
    else if (!await userManager.IsInRoleAsync(adminUser, adminRole))
    {
        await userManager.AddToRoleAsync(adminUser, adminRole);
    }
}

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
   .AddInteractiveServerRenderMode();

// Identity Endpoints
app.MapAdditionalIdentityEndpoints();

using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    if (!await roleManager.RoleExistsAsync("Admin"))
    {
        await roleManager.CreateAsync(new IdentityRole("Admin"));
    }
}

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

    // Admin Rolle erstellen falls sie noch nicht existiert
    if (!await roleManager.RoleExistsAsync("Admin"))
    {
        await roleManager.CreateAsync(new IdentityRole("Admin"));
    }

    // Admin Benutzer zur Rolle hinzufügen
    var user = await userManager.FindByEmailAsync("admin@itzi.at");

    if (user != null && !await userManager.IsInRoleAsync(user, "Admin"))
    {
        await userManager.AddToRoleAsync(user, "Admin");
        await userManager.AddToRoleAsync(user, "Admin");
    }
}

app.Run();