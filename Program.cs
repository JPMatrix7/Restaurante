using System.Globalization;
using DotNetEnv;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Restaurante.Data;
using Restaurante.Models;

// ---- carrega .env (se existir) antes de tudo ----
Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

// ---- monta a connection string a partir do .env ou do appsettings ----
string connectionString = BuildConnectionString(builder.Configuration);

// ---- serviços ----
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString, sql =>
        sql.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorNumbersToAdd: null)));

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 6;
        options.Password.RequireUppercase = false;
        options.Password.RequireDigit = true;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

// Política global: tudo exige autenticação por padrão.
// Endpoints públicos precisam ser marcados com [AllowAnonymous].
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var ptBR = new CultureInfo("pt-BR");
    options.DefaultRequestCulture = new RequestCulture(ptBR);
    options.SupportedCultures = new[] { ptBR };
    options.SupportedUICultures = new[] { ptBR };
});

builder.Services.AddControllersWithViews(options =>
{
    // Traduz para pt-BR as mensagens default de model binding/validation do ASP.NET Core
    var msg = options.ModelBindingMessageProvider;
    msg.SetValueIsInvalidAccessor(v => $"O valor '{v}' é inválido.");
    msg.SetValueMustBeANumberAccessor(f => $"O campo {f} deve ser um número.");
    msg.SetMissingBindRequiredValueAccessor(f => $"O campo {f} é obrigatório.");
    msg.SetMissingKeyOrValueAccessor(() => "É necessário informar uma chave e um valor.");
    msg.SetAttemptedValueIsInvalidAccessor((v, f) => $"O valor '{v}' não é válido para {f}.");
    msg.SetUnknownValueIsInvalidAccessor(f => $"O valor informado para {f} é inválido.");
    msg.SetValueMustNotBeNullAccessor(v => $"O valor '{v}' é inválido.");
    msg.SetNonPropertyAttemptedValueIsInvalidAccessor(v => $"O valor '{v}' é inválido.");
    msg.SetNonPropertyUnknownValueIsInvalidAccessor(() => "O valor informado é inválido.");
    msg.SetNonPropertyValueMustBeANumberAccessor(() => "O campo deve ser um número.");
});

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// ---- pipeline ----
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRequestLocalization();
app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// ---- seed automático ----
await DbInitializer.SeedAsync(app.Services);

app.Run();

// --------------------------------------------------------------------
// helper para construir a connection string
// prioridade: 1) variáveis de ambiente (inclusive .env)
//             2) ConnectionStrings:DefaultConnection do appsettings
// --------------------------------------------------------------------
static string BuildConnectionString(IConfiguration config)
{
    var host     = Environment.GetEnvironmentVariable("DB_HOST");
    var port     = Environment.GetEnvironmentVariable("DB_PORT");
    var database = Environment.GetEnvironmentVariable("DB_NAME");
    var user     = Environment.GetEnvironmentVariable("DB_USER");
    var password = Environment.GetEnvironmentVariable("DB_PASSWORD");

    if (!string.IsNullOrWhiteSpace(host) && !string.IsNullOrWhiteSpace(database))
    {
        var p = string.IsNullOrWhiteSpace(port) ? "1433" : port;
        return $"Server={host},{p};Database={database};User Id={user};Password={password};" +
               "TrustServerCertificate=True;MultipleActiveResultSets=true";
    }

    return config.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Configure DB_HOST/DB_NAME/DB_USER/DB_PASSWORD no .env ou 'ConnectionStrings:DefaultConnection' em appsettings.json.");
}
