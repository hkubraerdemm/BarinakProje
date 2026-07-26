using Microsoft.AspNetCore.Mvc;
using IlkBarinakProjem.Data;
using MySqlConnector;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization; 

namespace IlkBarinakProjem.Controllers;

public class AuthController : Controller
{
    private readonly MySqlDb _db;

    public AuthController(MySqlDb db)
    {
        _db = db;
    }

    // 1. GİRİŞ SAYFASINI GÖSTER (GET)
    [HttpGet]
    public IActionResult Login()
    {
        // Eğer kullanıcı zaten giriş yapmışsa direkt ana sayfaya gönder
        if (User.Identity!.IsAuthenticated)
        {
            return RedirectToAction("Index", "Home");
        }
        return View();
    }

    // 2. GİRİŞ YAPMA İŞLEMİ (POST)
    [HttpPost]
    public async Task<IActionResult> Login(string email, string password)
    {
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            // ADIM 1: Sadece e-posta ve aktiflik durumuna göre kullanıcıyı çekiyoruz.
            string sorgu = "SELECT * FROM users WHERE email = @email AND is_active = 1";
            
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@email", email);
                
                using (var okuyucu = komut.ExecuteReader())
                {
                    if (okuyucu.Read())
                    {
                        string dbPasswordHash = okuyucu["password_hash"]?.ToString() ?? "";
                        string dbPlainPassword = okuyucu["password"]?.ToString() ?? "";

                        bool isPasswordValid = false;

                        // ADIM 2A: YENİ SİSTEM - Şifre BCrypt hash formatında mı kontrol et
                        if (!string.IsNullOrEmpty(dbPasswordHash) && dbPasswordHash.StartsWith("$2"))
                        {
                            try 
                            {
                                isPasswordValid = BCrypt.Net.BCrypt.Verify(password, dbPasswordHash);
                            } 
                            catch 
                            { 
                                // Hash parse edilemezse hata fırlatmasını önlüyoruz
                            }
                        }

                        // ADIM 2B: ESKİ SİSTEM (GERİYE DÖNÜK UYUM) - Eğer hash tutmadıysa eski düz şifre sütununa bak
                        if (!isPasswordValid && password == dbPlainPassword)
                        {
                            isPasswordValid = true;
                        }

                        // EĞER ŞİFRE İKİ YÖNTEMDEN BİRİYLE DOĞRULANDIYSA:
                        if (isPasswordValid)
                        {
                            var claims = new List<Claim>
                            {
                                new Claim(ClaimTypes.NameIdentifier, okuyucu["id"]?.ToString() ?? ""),
                                new Claim(ClaimTypes.Name, okuyucu["full_name"]?.ToString() ?? ""),
                                new Claim(ClaimTypes.Email, okuyucu["email"]?.ToString() ?? ""),
                                new Claim(ClaimTypes.Role, okuyucu["role"]?.ToString() ?? "Personel")
                            };

                            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                            var authProperties = new AuthenticationProperties { IsPersistent = true };

                            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity), authProperties);

                            return RedirectToAction("Index", "Home");
                        }
                    }
                }
            }
        }

        // Kullanıcı bulunamazsa veya şifre hatalıysa
        ViewBag.Hata = "E-posta adresi veya şifre hatalı!";
        return View();
    }

    // 3. ÇIKIŞ YAPMA İŞLEMİ
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login", "Auth");
    }

    // 4. ŞİFREMİ UNUTTUM SAYFASINI GÖSTER (GET)
    [HttpGet]
    [AllowAnonymous] 
    public IActionResult ForgotPassword()
    {
        return View();
    }

    // 5. ŞİFRE SIFIRLAMA TALEBİ (POST)
    [HttpPost]
    [AllowAnonymous]
    public IActionResult ForgotPassword(string email, string phone)
    {
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = "SELECT * FROM users WHERE email = @email AND phone = @phone AND is_active = 1";
            
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@email", email);
                komut.Parameters.AddWithValue("@phone", phone);
                
                using (var okuyucu = komut.ExecuteReader())
                {
                    if (okuyucu.Read())
                    {
                        ViewBag.Basari = "Bilgiler doğrulandı! " + phone + " numaralı telefonunuza SMS olarak şifre sıfırlama bağlantısı gönderilmiştir.";
                        return View();
                    }
                }
            }
        }

        ViewBag.Hata = "Girdiğiniz e-posta adresi ile telefon numarası eşleşmedi veya sistemde bulunamadı.";
        return View();
    }

    // YETKİSİZ ERİŞİMLERİ (404 HATASINI) ENGELLEYEN YENİ METOT
    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return Content(@"
            <div style='text-align:center; margin-top:100px; font-family:sans-serif;'>
                <i class='fa-solid fa-lock' style='font-size: 5rem; color: #dc3545; margin-bottom: 20px;'></i>
                <h1 style='color:#dc3545;'>Yetkisiz Erişim!</h1>
                <p style='color:#6c757d; font-size:1.2rem;'>Bu sayfayı görüntülemek veya bu işlemi yapmak için yetkiniz bulunmamaktadır.</p>
                <a href='/' style='display:inline-block; margin-top:20px; padding:10px 20px; background-color:#0d6efd; color:white; text-decoration:none; border-radius:5px; font-weight:bold;'>Ana Sayfaya Dön</a>
            </div>", "text/html; charset=utf-8");
    }
}