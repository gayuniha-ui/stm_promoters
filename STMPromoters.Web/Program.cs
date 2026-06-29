using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http.Features;
using STMPromoters.Web.Data;
using STMPromoters.Web.Models;
using STMPromoters.Web.Services;

LoadDotEnv(Directory.GetCurrentDirectory());
LoadDotEnv(Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..")));

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProvider>();
    options.Providers.Add<Microsoft.AspNetCore.ResponseCompression.GzipCompressionProvider>();
});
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
builder.Services.AddScoped<UserAuthService>();
builder.Services.AddScoped<EmailOtpSender>();
builder.Services.AddSingleton<InMemoryRateLimiter>();
builder.Services.AddHttpClient("SemanticSearch", client =>
{
    var semanticBaseUrl = builder.Configuration["SemanticSearch:BaseUrl"];
    if (string.IsNullOrWhiteSpace(semanticBaseUrl))
        throw new InvalidOperationException("SemanticSearch:BaseUrl is required. Set it in appsettings or with SemanticSearch__BaseUrl.");
    client.BaseAddress = new Uri(semanticBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(builder.Configuration.GetValue<int>("SemanticSearch:TimeoutSeconds", 90));
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required. Set it in appsettings or with ConnectionStrings__DefaultConnection.");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("ConnectionStrings:DefaultConnection cannot be empty. Set it in appsettings or with ConnectionStrings__DefaultConnection.");
var databaseSection = builder.Configuration.GetRequiredSection("Database");
var dbContextPoolSize = databaseSection.GetValue<int>("DbContextPoolSize");
var commandTimeoutSeconds = databaseSection.GetValue<int>("CommandTimeoutSeconds");
var maxRetryCount = databaseSection.GetValue<int>("MaxRetryCount");
var maxRetryDelaySeconds = databaseSection.GetValue<int>("MaxRetryDelaySeconds");
var maxImagesPerProperty = databaseSection.GetValue<int>("MaxImagesPerProperty");
var maxImageBytes = databaseSection.GetValue<long>("MaxImageBytes");

builder.Services.Configure<FormOptions>(options =>
    options.MultipartBodyLengthLimit = checked(maxImageBytes * maxImagesPerProperty + 1024 * 1024));

builder.Services.AddDbContextPool<AppDbContext>(options =>
{
    options.UseNpgsql(connectionString, npgsqlOptions =>
    {
        npgsqlOptions.CommandTimeout(commandTimeoutSeconds);
        npgsqlOptions.EnableRetryOnFailure(
            maxRetryCount,
            TimeSpan.FromSeconds(maxRetryDelaySeconds),
            errorCodesToAdd: null);
    });
}, dbContextPoolSize);

var app = builder.Build();

if (databaseSection.GetValue<bool>("InitializeOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        db.Database.EnsureCreated();
        app.Logger.LogInformation("Database schema ensured successfully.");

        // Ensure the PostAdSubmissions table exists (idempotent) using lowercase identifiers
        db.Database.ExecuteSqlRaw(@"
            CREATE TABLE IF NOT EXISTS postadsubmissions (
                id uuid PRIMARY KEY,
                userid uuid,
                name varchar(150) NOT NULL,
                phone varchar(30) NOT NULL,
                email varchar(250),
                ownertype varchar(50),
                adtype varchar(30) NOT NULL,
                propertytype varchar(50) NOT NULL,
                title varchar(250) NOT NULL,
                price varchar(100) NOT NULL,
                priceamount numeric(18,2),
                assignedagentid uuid,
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
                reviewcomment varchar(1000),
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
        db.Database.ExecuteSqlRaw(@"
            CREATE TABLE IF NOT EXISTS agentregistrations (
                id uuid PRIMARY KEY,
                userid uuid,
                name varchar(150) NOT NULL,
                phone varchar(30) NOT NULL,
                email varchar(250) NOT NULL,
                agenttype varchar(50) NOT NULL,
                propertyspecialization varchar(100) NOT NULL,
                agencyname varchar(150),
                experienceyears integer,
                servicearea varchar(250) NOT NULL,
                reranumber varchar(100),
                message varchar(1000),
                consent boolean NOT NULL,
                status varchar(30) NOT NULL DEFAULT 'Pending',
                createdat timestamptz NOT NULL DEFAULT now()
            );
            ALTER TABLE agentregistrations ADD COLUMN IF NOT EXISTS propertyspecialization varchar(100) NOT NULL DEFAULT 'General Real Estate';
        ");
        db.Database.ExecuteSqlRaw(@"
            CREATE TABLE IF NOT EXISTS users (
                id uuid PRIMARY KEY,
                name varchar(150) NOT NULL,
                mobilenumber varchar(30) NOT NULL,
                email varchar(250) NOT NULL,
                passwordhash text NOT NULL,
                profileimage varchar(500),
                usertype varchar(30) NOT NULL DEFAULT 'Buyer',
                accountstatus varchar(30) NOT NULL DEFAULT 'Active',
                emailverified boolean NOT NULL DEFAULT true,
                failedloginattempts integer NOT NULL DEFAULT 0,
                lockoutuntil timestamptz,
                lastloginat timestamptz,
                deleterequestedat timestamptz,
                createdat timestamptz NOT NULL DEFAULT now(),
                updatedat timestamptz NOT NULL DEFAULT now()
            );
            ALTER TABLE users ADD COLUMN IF NOT EXISTS name varchar(150) NOT NULL DEFAULT '';
            ALTER TABLE users ADD COLUMN IF NOT EXISTS mobilenumber varchar(30);
            ALTER TABLE users ADD COLUMN IF NOT EXISTS email varchar(250) NOT NULL DEFAULT '';
            ALTER TABLE users ADD COLUMN IF NOT EXISTS passwordhash text;
            ALTER TABLE users ADD COLUMN IF NOT EXISTS profileimage varchar(500);
            ALTER TABLE users ADD COLUMN IF NOT EXISTS usertype varchar(30) NOT NULL DEFAULT 'Buyer';
            ALTER TABLE users ADD COLUMN IF NOT EXISTS accountstatus varchar(30) NOT NULL DEFAULT 'Active';
            ALTER TABLE users ADD COLUMN IF NOT EXISTS emailverified boolean NOT NULL DEFAULT true;
            ALTER TABLE users ADD COLUMN IF NOT EXISTS failedloginattempts integer NOT NULL DEFAULT 0;
            ALTER TABLE users ADD COLUMN IF NOT EXISTS lockoutuntil timestamptz;
            ALTER TABLE users ADD COLUMN IF NOT EXISTS lastloginat timestamptz;
            ALTER TABLE users ADD COLUMN IF NOT EXISTS deleterequestedat timestamptz;
            ALTER TABLE users ADD COLUMN IF NOT EXISTS createdat timestamptz NOT NULL DEFAULT now();
            ALTER TABLE users ADD COLUMN IF NOT EXISTS updatedat timestamptz NOT NULL DEFAULT now();
            CREATE INDEX IF NOT EXISTS ix_users_mobilenumber ON users (mobilenumber);
            CREATE UNIQUE INDEX IF NOT EXISTS ux_users_mobilenumber ON users (mobilenumber)
                WHERE mobilenumber IS NOT NULL AND btrim(mobilenumber) <> '';
            CREATE UNIQUE INDEX IF NOT EXISTS ux_users_email ON users (email);

            CREATE TABLE IF NOT EXISTS email_otps (
                id uuid PRIMARY KEY,
                userid uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                email varchar(250) NOT NULL,
                otphash text NOT NULL,
                purpose varchar(40) NOT NULL,
                expiresat timestamptz NOT NULL,
                attempts integer NOT NULL DEFAULT 0,
                resendcount integer NOT NULL DEFAULT 0,
                lastsentat timestamptz,
                verifiedat timestamptz,
                createdat timestamptz NOT NULL DEFAULT now()
            );
            CREATE INDEX IF NOT EXISTS ix_email_otps_userid ON email_otps (userid);
            CREATE INDEX IF NOT EXISTS ix_email_otps_email ON email_otps (email);
            CREATE INDEX IF NOT EXISTS ix_email_otps_purpose ON email_otps (purpose);
            CREATE INDEX IF NOT EXISTS ix_email_otps_expiresat ON email_otps (expiresat);

            CREATE TABLE IF NOT EXISTS user_roles (
                id uuid PRIMARY KEY,
                userid uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                rolename varchar(40) NOT NULL,
                createdat timestamptz NOT NULL DEFAULT now()
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ux_user_roles_user_role ON user_roles (userid, rolename);

            CREATE TABLE IF NOT EXISTS user_auth_tokens (
                id uuid PRIMARY KEY,
                userid uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                refreshtokenhash text NOT NULL,
                accesstokenid varchar(100) NOT NULL,
                expiresat timestamptz NOT NULL,
                revokedat timestamptz,
                lastusedat timestamptz,
                deviceinfo varchar(250),
                ipaddress varchar(64),
                createdat timestamptz NOT NULL DEFAULT now()
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ux_user_auth_tokens_refresh ON user_auth_tokens (refreshtokenhash);
            CREATE INDEX IF NOT EXISTS ix_user_auth_tokens_userid ON user_auth_tokens (userid);
            CREATE INDEX IF NOT EXISTS ix_user_auth_tokens_accesstokenid ON user_auth_tokens (accesstokenid);

            CREATE TABLE IF NOT EXISTS user_mobile_otps (
                id uuid PRIMARY KEY,
                userid uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                otphash text NOT NULL,
                expiresat timestamptz NOT NULL,
                attempts integer NOT NULL DEFAULT 0,
                resendcount integer NOT NULL DEFAULT 0,
                createdat timestamptz NOT NULL DEFAULT now(),
                verifiedat timestamptz
            );
            CREATE INDEX IF NOT EXISTS ix_user_mobile_otps_userid ON user_mobile_otps (userid);
            CREATE INDEX IF NOT EXISTS ix_user_mobile_otps_expiresat ON user_mobile_otps (expiresat);

            CREATE TABLE IF NOT EXISTS user_watchlist (
                id uuid PRIMARY KEY,
                userid uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                propertyid uuid NOT NULL REFERENCES postadsubmissions(id) ON DELETE CASCADE,
                createdat timestamptz NOT NULL DEFAULT now()
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ux_user_watchlist_user_property ON user_watchlist (userid, propertyid);

            CREATE TABLE IF NOT EXISTS recently_viewed_properties (
                id uuid PRIMARY KEY,
                userid uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                propertyid uuid NOT NULL REFERENCES postadsubmissions(id) ON DELETE CASCADE,
                viewedat timestamptz NOT NULL DEFAULT now()
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ux_recently_viewed_user_property ON recently_viewed_properties (userid, propertyid);
            CREATE INDEX IF NOT EXISTS ix_recently_viewed_viewedat ON recently_viewed_properties (viewedat DESC);

            CREATE TABLE IF NOT EXISTS property_enquiries (
                id uuid PRIMARY KEY,
                userid uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                propertyid uuid NOT NULL REFERENCES postadsubmissions(id) ON DELETE CASCADE,
                message varchar(1000),
                status varchar(30) NOT NULL DEFAULT 'Submitted',
                createdat timestamptz NOT NULL DEFAULT now()
            );
            CREATE INDEX IF NOT EXISTS ix_property_enquiries_userid ON property_enquiries (userid);
            CREATE INDEX IF NOT EXISTS ix_property_enquiries_propertyid ON property_enquiries (propertyid);

            CREATE TABLE IF NOT EXISTS site_visit_requests (
                id uuid PRIMARY KEY,
                userid uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                propertyid uuid NOT NULL REFERENCES postadsubmissions(id) ON DELETE CASCADE,
                preferredat timestamptz,
                message varchar(1000),
                status varchar(30) NOT NULL DEFAULT 'Requested',
                createdat timestamptz NOT NULL DEFAULT now()
            );
            CREATE INDEX IF NOT EXISTS ix_site_visit_requests_userid ON site_visit_requests (userid);
            CREATE INDEX IF NOT EXISTS ix_site_visit_requests_propertyid ON site_visit_requests (propertyid);

            CREATE TABLE IF NOT EXISTS property_comparisons (
                id uuid PRIMARY KEY,
                userid uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                propertyidscsv varchar(1000) NOT NULL,
                createdat timestamptz NOT NULL DEFAULT now()
            );
            CREATE INDEX IF NOT EXISTS ix_property_comparisons_userid ON property_comparisons (userid);

            CREATE TABLE IF NOT EXISTS security_audit_logs (
                id uuid PRIMARY KEY,
                userid uuid,
                eventtype varchar(80) NOT NULL,
                details varchar(500),
                ipaddress varchar(64),
                createdat timestamptz NOT NULL DEFAULT now()
            );
            CREATE INDEX IF NOT EXISTS ix_security_audit_logs_userid ON security_audit_logs (userid);
            CREATE INDEX IF NOT EXISTS ix_security_audit_logs_eventtype ON security_audit_logs (eventtype);
            CREATE INDEX IF NOT EXISTS ix_security_audit_logs_createdat ON security_audit_logs (createdat DESC);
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
                ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS userid uuid;
                ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS viewcount integer NOT NULL DEFAULT 0;
                ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS approvedat timestamptz;
                ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS soldat timestamptz;
                ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS priceamount numeric(18,2);
                ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS assignedagentid uuid;
                ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS reviewcomment varchar(1000);
                ALTER TABLE agentregistrations ADD COLUMN IF NOT EXISTS userid uuid;
                ALTER TABLE users ADD COLUMN IF NOT EXISTS emailverified boolean NOT NULL DEFAULT false;
                ALTER TABLE users ADD COLUMN IF NOT EXISTS updatedat timestamptz NOT NULL DEFAULT now();
                UPDATE users SET accountstatus = 'Active' WHERE accountstatus = 'PendingEmailVerification' AND emailverified = true;
                ALTER TABLE users ALTER COLUMN accountstatus SET DEFAULT 'Active';
                ALTER TABLE users ALTER COLUMN emailverified SET DEFAULT true;
                DROP INDEX IF EXISTS ux_users_username;
                DROP INDEX IF EXISTS ux_users_googleaccountid;
                CREATE INDEX IF NOT EXISTS ix_users_mobilenumber ON users (mobilenumber);
                CREATE UNIQUE INDEX IF NOT EXISTS ux_users_mobilenumber ON users (mobilenumber)
                    WHERE mobilenumber IS NOT NULL AND btrim(mobilenumber) <> '';
                UPDATE postadsubmissions
                SET priceamount = CASE
                    WHEN lower(price) ~ '(cr|crore)' THEN
                        substring(replace(price, ',', '') from '[0-9]+([.][0-9]+)?')::numeric * 10000000
                    WHEN lower(price) ~ '(lakh|lac|[0-9.][[:space:]]*l([^a-z]|$))' THEN
                        substring(replace(price, ',', '') from '[0-9]+([.][0-9]+)?')::numeric * 100000
                    ELSE substring(replace(price, ',', '') from '[0-9]+([.][0-9]+)?')::numeric
                END
                WHERE substring(replace(price, ',', '') from '[0-9]+([.][0-9]+)?') IS NOT NULL
                  AND (
                    priceamount IS NULL
                    OR (
                        priceamount <= 1000
                        AND lower(price) ~ '(cr|crore|lakh|lac|[0-9.][[:space:]]*l([^a-z]|$))'
                    )
                  );
                CREATE INDEX IF NOT EXISTS ix_postadsubmissions_status_createdat
                    ON postadsubmissions (status, createdat DESC);
                CREATE INDEX IF NOT EXISTS ix_postadsubmissions_userid
                    ON postadsubmissions (userid);
                CREATE INDEX IF NOT EXISTS ix_postadsubmissions_status_approvedat
                    ON postadsubmissions (status, approvedat DESC);
                CREATE INDEX IF NOT EXISTS ix_postad_images_submission_index
                    ON postad_images (postadsubmissionid, imageindex);
                CREATE INDEX IF NOT EXISTS ix_postadsubmissions_status_priceamount
                    ON postadsubmissions (status, priceamount);
                CREATE INDEX IF NOT EXISTS ix_postadsubmissions_status_adtype
                    ON postadsubmissions (status, adtype);
                CREATE INDEX IF NOT EXISTS ix_postadsubmissions_status_propertytype
                    ON postadsubmissions (status, propertytype);
                CREATE INDEX IF NOT EXISTS ix_postadsubmissions_status_viewcount
                    ON postadsubmissions (status, viewcount DESC);
                CREATE INDEX IF NOT EXISTS ix_agentregistrations_status_createdat
                    ON agentregistrations (status, createdat DESC);
                CREATE INDEX IF NOT EXISTS ix_agentregistrations_userid
                    ON agentregistrations (userid);
                CREATE INDEX IF NOT EXISTS ix_postadsubmissions_assignedagentid
                    ON postadsubmissions (assignedagentid);
                DO $$
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_postadsubmissions_agent') THEN
                        ALTER TABLE postadsubmissions
                            ADD CONSTRAINT fk_postadsubmissions_agent
                            FOREIGN KEY (assignedagentid) REFERENCES agentregistrations(id) ON DELETE SET NULL;
                    END IF;
                END $$;
            ");
        }
        catch { /* best-effort; ignore */ }

        var adminUsername = builder.Configuration["AdminPanel:Username"];
        if (string.IsNullOrWhiteSpace(adminUsername))
            throw new InvalidOperationException("AdminPanel:Username is required. Set it in appsettings or with AdminPanel__Username.");
        var initialPassword = builder.Configuration["AdminPanel:Password"];
        if (string.IsNullOrWhiteSpace(initialPassword))
            throw new InvalidOperationException("AdminPanel:Password is required. Set it in appsettings or with AdminPanel__Password.");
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
    app.UseExceptionHandler("/500");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseResponseCompression();
app.UseStatusCodePagesWithReExecute("/404");
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers.TryAdd("X-Content-Type-Options", "nosniff");
    headers.TryAdd("X-Frame-Options", "SAMEORIGIN");
    headers.TryAdd("Referrer-Policy", "strict-origin-when-cross-origin");
    headers.TryAdd("Permissions-Policy", "camera=(), microphone=(), geolocation=(self)");
    headers.TryAdd("Content-Security-Policy",
        "default-src 'self'; " +
        "script-src 'self' 'unsafe-inline' https://cdnjs.cloudflare.com https://www.googletagmanager.com https://www.google-analytics.com; " +
        "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com https://cdnjs.cloudflare.com; " +
        "font-src 'self' https://fonts.gstatic.com https://cdnjs.cloudflare.com data:; " +
        "img-src 'self' data: https:; " +
        "frame-src 'self' https://www.youtube.com https://www.youtube-nocookie.com https://www.google.com; " +
        "connect-src 'self' https://www.google-analytics.com https://www.googletagmanager.com; " +
        "base-uri 'self'; form-action 'self'; frame-ancestors 'self'; upgrade-insecure-requests");
    if (!app.Environment.IsDevelopment())
        headers.TryAdd("Strict-Transport-Security", "max-age=31536000; includeSubDomains");

    await next();
});
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();

static void LoadDotEnv(string directory)
{
    var path = Path.Combine(directory, ".env");
    if (!File.Exists(path)) return;

    foreach (var rawLine in File.ReadAllLines(path))
    {
        var line = rawLine.Trim();
        if (line.Length == 0 || line.StartsWith('#') || !line.Contains('=')) continue;

        var parts = line.Split('=', 2);
        var name = parts[0].Trim();
        var value = parts[1].Trim().Trim('"').Trim('\'');
        if (name.Length == 0 || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(name))) continue;

        Environment.SetEnvironmentVariable(name, value);
    }
}
