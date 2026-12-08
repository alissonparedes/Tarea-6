using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using MySqlConnector;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options => {
    options.Cookie.Name = "LoginDemo.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context => { context.Response.StatusCode = 401; return Task.CompletedTask; };
    options.Events.OnRedirectToAccessDenied = context => { context.Response.StatusCode = 403; return Task.CompletedTask; };
});
builder.Services.AddAuthorization();
var app = builder.Build();
// Inicialización automática e idempotente de MySQL al arrancar.
var db = new MySqlConnectionStringBuilder(builder.Configuration.GetConnectionString("MySql"));
var database = db.Database;
if (database != "login_demo") throw new InvalidOperationException("Se esperaba la base login_demo.");
db.Database = "";
await using (var server = new MySqlConnection(db.ConnectionString))
{
    await server.OpenAsync();
    await using var create = new MySqlCommand("CREATE DATABASE IF NOT EXISTS login_demo CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci", server);
    await create.ExecuteNonQueryAsync();
    await server.ChangeDatabaseAsync(database);
    await using var table = new MySqlCommand("CREATE TABLE IF NOT EXISTS usuarios (id INT AUTO_INCREMENT PRIMARY KEY, usuario VARCHAR(80) NOT NULL UNIQUE, clave_hash VARCHAR(200) NOT NULL)", server);
    await table.ExecuteNonQueryAsync();
    var salt = System.Security.Cryptography.RandomNumberGenerator.GetBytes(16);
    var hash = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2("Paola1234", salt, 600000, System.Security.Cryptography.HashAlgorithmName.SHA256, 32);
    await using var seed = new MySqlCommand("INSERT INTO usuarios (usuario, clave_hash) VALUES ('Paola', @hash) ON DUPLICATE KEY UPDATE usuario=usuario", server);
    seed.Parameters.AddWithValue("@hash", Convert.ToHexString(salt) + ":" + Convert.ToHexString(hash));
    await seed.ExecuteNonQueryAsync();
}
app.Logger.LogInformation("Base login_demo inicializada correctamente.");
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapPost("/api/auth/login", async (LoginRequest request, HttpContext context, IConfiguration config) => {
    if (string.IsNullOrWhiteSpace(request.Usuario) || string.IsNullOrEmpty(request.Clave)) return Results.BadRequest(new { mensaje = "Complete los campos." });
    await using var connection = new MySqlConnection(config.GetConnectionString("MySql"));
    await connection.OpenAsync();
    await using var command = new MySqlCommand("SELECT id, usuario, clave_hash FROM usuarios WHERE usuario = @usuario LIMIT 1", connection);
    command.Parameters.AddWithValue("@usuario", request.Usuario.Trim());
    await using var reader = await command.ExecuteReaderAsync();
    if (!await reader.ReadAsync()) return Results.Json(new { mensaje = "Credenciales incorrectas." }, statusCode: 401);
    var hash = reader.GetString(2);
    var parts = hash.Split(':');
    var calculated = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(request.Clave, Convert.FromHexString(parts[0]), 600000, System.Security.Cryptography.HashAlgorithmName.SHA256, 32);
    if (!System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(calculated, Convert.FromHexString(parts[1]))) return Results.Json(new { mensaje = "Credenciales incorrectas." }, statusCode: 401);
    var usuario = reader.GetString(1);
    var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, reader.GetInt32(0).ToString()), new Claim(ClaimTypes.Name, usuario) }, CookieAuthenticationDefaults.AuthenticationScheme);
    await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    return Results.Ok(new { usuario });
});
app.MapGet("/api/auth/session", (ClaimsPrincipal user) => Results.Ok(new { usuario = user.Identity!.Name })).RequireAuthorization();
app.MapPost("/api/auth/logout", async (HttpContext context) => { await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme); return Results.Ok(new { mensaje = "Sesión cerrada." }); });
app.MapFallbackToFile("index.html");
app.Run();
record LoginRequest(string Usuario, string Clave);
