using IlkBarinakProjem.Data;
using Microsoft.AspNetCore.Authentication.Cookies; // Güvenlik kütüphanesi

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// MySqlDb Sınıfını Servis Olarak Ekliyoruz
builder.Services.AddSingleton<MySqlDb>();

// ==========================================
// GÜVENLİK VE ÇEREZ (COOKIE) AYARLARI
// ==========================================
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Auth/Login"; // Giriş yapmamış biri gelirse buraya yönlendir
        options.LogoutPath = "/Auth/Logout"; // Çıkış yapma adresi
        options.AccessDeniedPath = "/Auth/AccessDenied"; // Yetkisi olmayan bir sayfaya girmeye çalışırsa
        options.Cookie.Name = "OttimoAuthCookie"; // Tarayıcıdaki çerezin adı
        options.ExpireTimeSpan = TimeSpan.FromHours(8); // 8 saat işlem yapılmazsa otomatik çıkış yap
        options.SlidingExpiration = true;
    });
// ==========================================

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// GÜVENLİK ORTA KATMANLARI (Sıralama çok önemlidir, UseRouting'den sonra olmalı)
app.UseAuthentication(); // 1. Sen kimsin? (Kimlik Doğrulama)
app.UseAuthorization();  // 2. Yetkin var mı? (Yetkilendirme)

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();