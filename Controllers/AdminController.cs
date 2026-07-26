using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using IlkBarinakProjem.Data;
using MySqlConnector;
using System.Collections.Generic;
using System;

namespace IlkBarinakProjem.Controllers;

[Authorize]
public class AdminController : Controller
{
    private readonly MySqlDb _db;
    public AdminController(MySqlDb db) { _db = db; }

    // 1. PERSONEL LİSTESİ (Sadece Yönetici ve Veteriner Girebilir)
    [Authorize(Roles = "Yonetici,Veteriner")]
    public IActionResult PersonelListesi()
    {
        var liste = new List<dynamic>();
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = "SELECT id, full_name, username, email, phone, role, is_active FROM users WHERE deleted_at IS NULL";
            using (var komut = new MySqlCommand(sorgu, baglanti))
            using (var okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    liste.Add(new {
                        Id = okuyucu["id"],
                        FullName = okuyucu["full_name"],
                        Username = okuyucu["username"],
                        Email = okuyucu["email"] != DBNull.Value ? okuyucu["email"].ToString() : "-",
                        Phone = okuyucu["phone"] != DBNull.Value ? okuyucu["phone"].ToString() : "-",
                        Role = okuyucu["role"] != DBNull.Value ? okuyucu["role"].ToString() : "Personel",
                        IsActive = Convert.ToBoolean(okuyucu["is_active"])
                    });
                }
            }
        }
        return View(liste);
    }

    // 2. GÖNÜLLÜ YÖNETİMİ (Sadece Yönetici ve Veteriner Girebilir)
    [Authorize(Roles = "Yonetici,Veteriner")]
    public IActionResult GonulluYonetimi()
    {
        var liste = new List<dynamic>();
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = "SELECT id, full_name, phone, email, skills, is_active FROM volunteers WHERE deleted_at IS NULL";
            using (var komut = new MySqlCommand(sorgu, baglanti))
            using (var okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    liste.Add(new {
                        Id = okuyucu["id"],
                        FullName = okuyucu["full_name"],
                        Phone = okuyucu["phone"] != DBNull.Value ? okuyucu["phone"].ToString() : "-",
                        Email = okuyucu["email"] != DBNull.Value ? okuyucu["email"].ToString() : "-",
                        Skills = okuyucu["skills"] != DBNull.Value ? okuyucu["skills"].ToString() : "-",
                        IsActive = Convert.ToBoolean(okuyucu["is_active"])
                    });
                }
            }
        }
        return View(liste);
    }

    // 3. KİŞİSEL AJANDA (Buna herkes girebilir)
    public IActionResult KisiselAjanda()
    {
        return View();
    }

    [HttpPost]
    [Authorize(Roles = "Yonetici,Veteriner")]
    public IActionResult PersonelEkle(string FullName, string Username, string Password, string Phone, string Email, string Role)
    {
        // Şifreyi veritabanına kaydetmeden önce BCrypt ile güvenli hale getiriyoruz
        string hashedPassword = BCrypt.Net.BCrypt.HashPassword(Password);

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = @"INSERT INTO users (full_name, username, password_hash, phone, email, role, is_active) 
                             VALUES (@f, @u, @pass, @p, @e, @r, 1)";
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@f", FullName);
                komut.Parameters.AddWithValue("@u", Username);
                komut.Parameters.AddWithValue("@pass", hashedPassword); 
                komut.Parameters.AddWithValue("@p", string.IsNullOrWhiteSpace(Phone) ? DBNull.Value : Phone);
                komut.Parameters.AddWithValue("@e", string.IsNullOrWhiteSpace(Email) ? DBNull.Value : Email);
                komut.Parameters.AddWithValue("@r", Role);
                komut.ExecuteNonQuery();
            }
        }
        return RedirectToAction("PersonelListesi");
    }

    [HttpPost]
    [Authorize(Roles = "Yonetici,Veteriner")]
    public IActionResult GonulluEkle(string FullName, string Phone, string Email, string Skills)
    {
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = @"INSERT INTO volunteers (full_name, phone, email, skills, is_active) 
                             VALUES (@f, @p, @e, @s, 1)";
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@f", FullName);
                komut.Parameters.AddWithValue("@p", string.IsNullOrWhiteSpace(Phone) ? DBNull.Value : Phone);
                komut.Parameters.AddWithValue("@e", string.IsNullOrWhiteSpace(Email) ? DBNull.Value : Email);
                komut.Parameters.AddWithValue("@s", string.IsNullOrWhiteSpace(Skills) ? DBNull.Value : Skills);
                komut.ExecuteNonQuery();
            }
        }
        return RedirectToAction("GonulluYonetimi");
    }

    [HttpPost]
    [Authorize(Roles = "Yonetici,Veteriner")]
    public IActionResult PersonelDuzenle(int Id, string FullName, string Username, string Phone, string Email, string Role, int IsActive)
    {
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = @"UPDATE users SET 
                             full_name = @f, 
                             username = @u, 
                             phone = @p, 
                             email = @e, 
                             role = @r, 
                             is_active = @a 
                             WHERE id = @id";
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@id", Id);
                komut.Parameters.AddWithValue("@f", FullName);
                komut.Parameters.AddWithValue("@u", Username);
                komut.Parameters.AddWithValue("@p", string.IsNullOrWhiteSpace(Phone) ? DBNull.Value : Phone);
                komut.Parameters.AddWithValue("@e", string.IsNullOrWhiteSpace(Email) ? DBNull.Value : Email);
                komut.Parameters.AddWithValue("@r", Role);
                komut.Parameters.AddWithValue("@a", IsActive);
                komut.ExecuteNonQuery();
            }
        }
        return RedirectToAction("PersonelListesi");
    }

    // TAKVİMDEN GELEN ETKİNLİKLERİ VERİTABANINA KAYDETME METODU
    [HttpPost]
    public IActionResult EtkinlikKaydet(string baslik, string tarih)
    {
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = "INSERT INTO ajanda_notlari (baslik, detay, etkinlik_tarihi, durum) VALUES (@b, 'Takvimden eklendi', @t, 'BEKLIYOR')";
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@b", baslik);
                komut.Parameters.AddWithValue("@t", Convert.ToDateTime(tarih));
                komut.ExecuteNonQuery();
            }
        }
        return Ok();
    }

    // YENİ: ETKİNLİK GÜNCELLEME METODU
    [HttpPost]
    public IActionResult EtkinlikGuncelle(string id, string baslik, string tarih)
    {
        string netId = id.Replace("ajanda_", ""); 

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = "UPDATE ajanda_notlari SET baslik = @b, etkinlik_tarihi = @t WHERE id = @id";
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@id", netId);
                komut.Parameters.AddWithValue("@b", baslik);
                komut.Parameters.AddWithValue("@t", Convert.ToDateTime(tarih));
                komut.ExecuteNonQuery();
            }
        }
        return Ok();
    }

    // VERİTABANINDAKİ ETKİNLİKLERİ TAKVİME RENKLERİYLE ÇEKEN METOT
    [HttpGet]
    public IActionResult AjandaEtkinlikleriGetir()
    {
        var etkinlikler = new List<object>();
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = "SELECT id, baslik, etkinlik_tarihi, durum FROM ajanda_notlari WHERE durum != 'IPTAL'";
            using (var komut = new MySqlCommand(sorgu, baglanti))
            using (var okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    string renk = "#0d6efd"; 
                    string durum = okuyucu["durum"].ToString();
                    DateTime tarih = Convert.ToDateTime(okuyucu["etkinlik_tarihi"]);
                    string baslik = okuyucu["baslik"].ToString();
                    
                    if (durum == "YAPILDI") 
                    {
                        renk = "#6c757d"; 
                        if (!baslik.StartsWith("[Tamamlandı]")) baslik = "[Tamamlandı] " + baslik;
                    }
                    else if (tarih.Date < DateTime.Now.Date) 
                    {
                        renk = "#6c757d"; 
                    }
                    else if ((tarih.Date - DateTime.Now.Date).Days <= 3) 
                    {
                        renk = "#dc3545"; 
                    }

                    etkinlikler.Add(new {
                        id = "ajanda_" + okuyucu["id"],
                        title = baslik,
                        start = tarih.ToString("yyyy-MM-dd"),
                        backgroundColor = renk,
                        borderColor = renk,
                        allDay = true
                    });
                }
            }
        }
        return Json(etkinlikler);
    }

    [HttpPost]
    public IActionResult AjandaIslemGuncelle(string id, string islem)
    {
        string netId = id.Replace("ajanda_", ""); 

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = "";
            if (islem == "sil")
            {
                sorgu = "DELETE FROM ajanda_notlari WHERE id = @id";
            }
            else if (islem == "yapildi")
            {
                sorgu = "UPDATE ajanda_notlari SET durum = 'YAPILDI' WHERE id = @id";
            }

            if (!string.IsNullOrEmpty(sorgu))
            {
                using (var komut = new MySqlCommand(sorgu, baglanti))
                {
                    komut.Parameters.AddWithValue("@id", netId);
                    komut.ExecuteNonQuery();
                }
            }
        }
        return Ok();
    }
}