using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using STMPromoters.Web.Data;
using STMPromoters.Web.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// Add services to the container.
builder.Services.AddControllersWithViews();
var dataProtectionKeysPath = Path.Combine(builder.Environment.ContentRootPath, ".keys");
Directory.CreateDirectory(dataProtectionKeysPath);
builder.Services.AddDataProtection()
    .SetApplicationName("STMPromoters.Web")
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Admin/Login";
        options.AccessDeniedPath = "/Admin/Login";
        options.Cookie.Name = "STM.Admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });
builder.Services.AddScoped<IPasswordHasher<AdminAccount>, PasswordHasher<AdminAccount>>();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Host=localhost;Port=5432;Database=stm_promoters_db;Username=postgres;Password=Thiaga@123";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        db.Database.EnsureCreated();
        app.Logger.LogInformation("Database schema ensured successfully.");

        // Ensure the PostAdSubmissions table exists (idempotent) using lowercase identifiers
        db.Database.ExecuteSqlRaw(@"
            CREATE TABLE IF NOT EXISTS postadsubmissions (
                id uuid PRIMARY KEY,
                name varchar(150) NOT NULL,
                phone varchar(30) NOT NULL,
                email varchar(250),
                ownertype varchar(50),
                adtype varchar(30) NOT NULL,
                propertytype varchar(50) NOT NULL,
                title varchar(250) NOT NULL,
                price varchar(100) NOT NULL,
                location varchar(250) NOT NULL,
                address varchar(250),
                landarea numeric(18,2),
                landareaunit varchar(30),
                builtuparea numeric(18,2),
                builtupareaunit varchar(30),
                bedrooms varchar(30),
                bathrooms varchar(30),
                facing varchar(50) NOT NULL,
                propertyage varchar(50),
                roadwidth varchar(50),
                availability varchar(50),
                deposit varchar(100),
                rentalpreference varchar(50),
                watersource varchar(50),
                cropsoil varchar(150),
                suitablefor varchar(150),
                commercialfacilities varchar(250),
                approval varchar(50),
                utilities varchar(50),
                amenities varchar(1000),
                youtubeurl varchar(250),
                instagramurl varchar(250),
                hometour varchar(50),
                hometournotes varchar(300),
                description varchar(4000) NOT NULL,
                consent boolean,
                imagescount integer,
                status varchar(30) NOT NULL,
                viewcount integer NOT NULL DEFAULT 0,
                approvedat timestamptz,
                soldat timestamptz,
                createdat timestamptz DEFAULT now()
            );
        ");
        db.Database.ExecuteSqlRaw(@"
            CREATE TABLE IF NOT EXISTS adminaccounts (
                username varchar(100) PRIMARY KEY,
                passwordhash text NOT NULL,
                updatedat timestamptz NOT NULL DEFAULT now()
            );
        ");
        // Ensure images table exists (idempotent) using lowercase identifiers
        db.Database.ExecuteSqlRaw(@"
            CREATE TABLE IF NOT EXISTS postad_images (
                id uuid PRIMARY KEY,
                postadsubmissionid uuid NOT NULL,
                imageindex smallint NOT NULL,
                filename varchar(255),
                contenttype varchar(100),
                data bytea,
                createdat timestamptz DEFAULT now(),
                CONSTRAINT fk_postad FOREIGN KEY (postadsubmissionid) REFERENCES postadsubmissions(id) ON DELETE CASCADE
            );
        ");

        // Keep existing installations in sync without destructive migrations.
        try
        {
            db.Database.ExecuteSqlRaw(@"
                ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS createdat timestamptz DEFAULT now();
                ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS viewcount integer NOT NULL DEFAULT 0;
                ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS approvedat timestamptz;
                ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS soldat timestamptz;
            ");
        }
        catch { /* best-effort; ignore */ }

        var adminUsername = builder.Configuration["AdminPanel:Username"] ?? "admin";
        var initialPassword = builder.Configuration["AdminPanel:Password"] ?? "ChangeThisPassword!";
        if (!db.AdminAccounts.Any(x => x.Username == adminUsername))
        {
            var account = new AdminAccount { Username = adminUsername };
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AdminAccount>>();
            account.PasswordHash = hasher.HashPassword(account, initialPassword);
            db.AdminAccounts.Add(account);
            db.SaveChanges();
        }
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Database schema creation failed. The application will continue without startup DB initialization.");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
