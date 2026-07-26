using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using IlkBarinakProjem.Data;
using MySqlConnector;
using System;
using System.Collections.Generic;

namespace IlkBarinakProjem.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly MySqlDb _db;

    public HomeController(MySqlDb db)
    {
        _db = db;
    }

    public IActionResult Index()
    {
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();

            // 1. BARINAKTAKİ TOPLAM HAYVAN (Sahiplendirilenler, Kayıplar ve Ölenler Hariç)
            string sorguToplam = "SELECT COUNT(*) FROM animals WHERE deleted_at IS NULL AND main_status IN ('BARINAKTA', 'KARANTINADA', 'TEDAVIDE')";
            using (var komut = new MySqlCommand(sorguToplam, baglanti)) 
            {
                ViewBag.Toplam = Convert.ToInt32(komut.ExecuteScalar());
            }

            // 2. SAHİPLENDİRİLEN HAYVANLAR (Yuva Bulanlar)
            string sorguSahiplenilen = "SELECT COUNT(*) FROM animals WHERE deleted_at IS NULL AND main_status LIKE '%SAHIPLEN%'";
            using (var komut = new MySqlCommand(sorguSahiplenilen, baglanti)) 
            {
                ViewBag.Sahiplendirilen = Convert.ToInt32(komut.ExecuteScalar());
            }

            // 3. HASTA / TEDAVİ GÖREN HAYVANLAR (Tedavide VEYA Karantinada olanların toplamı)
            string sorguHasta = "SELECT COUNT(*) FROM animals WHERE deleted_at IS NULL AND main_status IN ('TEDAVIDE', 'KARANTINADA')";
            using (var komut = new MySqlCommand(sorguHasta, baglanti)) 
            {
                ViewBag.Hasta = Convert.ToInt32(komut.ExecuteScalar());
            }

            // 4. KİŞİSEL AJANDA BİLDİRİMLERİ (Sadece Bekleyen ve bugünü geçmemiş/bugün olan görevler)
            var bildirimler = new List<dynamic>();
            string sorguAjanda = "SELECT id, baslik, detay FROM ajanda_notlari WHERE durum = 'BEKLIYOR' AND DATE(etkinlik_tarihi) <= CURDATE() ORDER BY etkinlik_tarihi ASC LIMIT 5";
            using (var komut = new MySqlCommand(sorguAjanda, baglanti))
            using (var okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    bildirimler.Add(new {
                        Id = "ajanda_" + okuyucu["id"],
                        Baslik = okuyucu["baslik"].ToString(),
                        Detay = okuyucu["detay"].ToString(),
                        Tip = "primary"
                    });
                }
            }
            ViewBag.Bildirimler = bildirimler;

            // 5. KRİTİK DURUMLAR ÖZETİ (Karantina ve Tedavi Sayıları)
            string sorguKarantina = "SELECT COUNT(*) FROM animals WHERE deleted_at IS NULL AND main_status = 'KARANTINADA'";
            using (var komut = new MySqlCommand(sorguKarantina, baglanti)) 
            { 
                ViewBag.KarantinaSayisi = Convert.ToInt32(komut.ExecuteScalar()); 
            }

            string sorguTedavi = "SELECT COUNT(*) FROM animals WHERE deleted_at IS NULL AND main_status = 'TEDAVIDE'";
            using (var komut = new MySqlCommand(sorguTedavi, baglanti)) 
            { 
                ViewBag.TedaviSayisi = Convert.ToInt32(komut.ExecuteScalar()); 
            }

            // 6. AKTİF SAHA İHBARLARI
            var aktifIhbarlar = new List<dynamic>();
            string sorguIhbar = @"SELECT id, complaint_no, complaint_type, location_text, status 
                                  FROM complaints 
                                  WHERE deleted_at IS NULL AND status NOT IN ('TAMAMLANDI', 'IPTAL') 
                                  ORDER BY created_at DESC LIMIT 5";
            using (var komut = new MySqlCommand(sorguIhbar, baglanti))
            using (var okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    aktifIhbarlar.Add(new {
                        Id = okuyucu["id"],
                        ComplaintNo = okuyucu["complaint_no"].ToString(),
                        Type = okuyucu["complaint_type"].ToString().Replace("_", " "),
                        Location = okuyucu["location_text"] != DBNull.Value ? okuyucu["location_text"].ToString() : "Belirtilmemiş",
                        Status = okuyucu["status"].ToString()
                    });
                }
            }
            ViewBag.AktifIhbarlar = aktifIhbarlar;
        }

        return View();
    }
}
