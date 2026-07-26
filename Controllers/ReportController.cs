using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using IlkBarinakProjem.Data;
using MySqlConnector;
using System.Collections.Generic;
using System;

namespace IlkBarinakProjem.Controllers;

[Authorize]
public class ReportController : Controller
{
    private readonly MySqlDb _db;

    public ReportController(MySqlDb db)
    {
        _db = db;
    }

    public IActionResult Index()
    {
        var model = new Dictionary<string, int>();
        var sonEklenenler = new List<dynamic>();
        var yaklasanAsilar = new List<dynamic>();

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();

            // 1. GENEL DURUM İSTATİSTİKLERİ
            model["ToplamHayvan"] = GetCount(baglanti, "SELECT COUNT(*) FROM animals WHERE deleted_at IS NULL");
            model["Barinakta"] = GetCount(baglanti, "SELECT COUNT(*) FROM animals WHERE main_status = 'BARINAKTA' AND deleted_at IS NULL");
            model["Tedavide"] = GetCount(baglanti, "SELECT COUNT(*) FROM animals WHERE main_status = 'TEDAVIDE' AND deleted_at IS NULL");
            model["Karantinada"] = GetCount(baglanti, "SELECT COUNT(*) FROM animals WHERE main_status = 'KARANTINADA' AND deleted_at IS NULL");
            model["Gozlemde"] = GetCount(baglanti, "SELECT COUNT(*) FROM animals WHERE main_status = 'GOZLEMDE' AND deleted_at IS NULL");
            model["Sahiplendirilen"] = GetCount(baglanti, "SELECT COUNT(*) FROM animals WHERE main_status = 'SAHIPLENDIRILDI' AND deleted_at IS NULL");
            model["Vefat"] = GetCount(baglanti, "SELECT COUNT(*) FROM animals WHERE main_status = 'VEFAT' AND deleted_at IS NULL");

            // 2. DEMOGRAFİK DAĞILIM (TÜR VE CİNSİYET)
            model["Kopek"] = GetCount(baglanti, "SELECT COUNT(*) FROM animals WHERE species_id = 1 AND deleted_at IS NULL");
            model["Kedi"] = GetCount(baglanti, "SELECT COUNT(*) FROM animals WHERE species_id = 2 AND deleted_at IS NULL");
            model["DigerTur"] = GetCount(baglanti, "SELECT COUNT(*) FROM animals WHERE species_id NOT IN (1,2) AND deleted_at IS NULL");
            model["Erkek"] = GetCount(baglanti, "SELECT COUNT(*) FROM animals WHERE sex = 'ERKEK' AND deleted_at IS NULL");
            model["Disi"] = GetCount(baglanti, "SELECT COUNT(*) FROM animals WHERE sex = 'DISI' AND deleted_at IS NULL");

            // 3. TIBBİ İŞLEM ÖZETİ
            model["ToplamMuayene"] = GetCount(baglanti, "SELECT COUNT(*) FROM health_examinations WHERE deleted_at IS NULL");
            // DİKKAT: Eski vaccines tablosu yerine vaccinations tablosuna bağlandı
            model["ToplamAsi"] = GetCount(baglanti, "SELECT COUNT(*) FROM vaccinations WHERE deleted_at IS NULL");

            // 4. SON EKLENEN 10 HAYVAN LİSTESİ
            string sonKayıtSorgu = @"SELECT local_code, name, sex, main_status, created_at 
                                     FROM animals WHERE deleted_at IS NULL 
                                     ORDER BY created_at DESC LIMIT 10";
            using (var komut = new MySqlCommand(sonKayıtSorgu, baglanti))
            using (var okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    sonEklenenler.Add(new {
                        Code = okuyucu["local_code"].ToString(),
                        Name = okuyucu["name"] != DBNull.Value ? okuyucu["name"].ToString() : "İsimsiz",
                        Sex = okuyucu["sex"].ToString(),
                        Status = okuyucu["main_status"].ToString(),
                        Date = Convert.ToDateTime(okuyucu["created_at"]).ToString("dd.MM.yyyy")
                    });
                }
            }

            // 5. YAKLAŞAN AŞILAR LİSTESİ (Önümüzdeki 15 Gün)
            // DİKKAT: Doğru tabloya yönlendirildi ve silinmiş (soft-delete) kayıtlar filtrelendi
            string asiSorgu = @"SELECT v.vaccine_name, v.next_due_date, a.name, a.local_code 
                                FROM vaccinations v 
                                JOIN animals a ON v.animal_id = a.id 
                                WHERE v.deleted_at IS NULL AND a.deleted_at IS NULL 
                                  AND v.next_due_date >= CURDATE() 
                                  AND v.next_due_date <= DATE_ADD(CURDATE(), INTERVAL 15 DAY)
                                ORDER BY v.next_due_date ASC LIMIT 10";
            using (var komut = new MySqlCommand(asiSorgu, baglanti))
            using (var okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    yaklasanAsilar.Add(new {
                        Code = okuyucu["local_code"].ToString(),
                        Name = okuyucu["name"] != DBNull.Value ? okuyucu["name"].ToString() : "İsimsiz",
                        Vaccine = okuyucu["vaccine_name"].ToString(),
                        Date = Convert.ToDateTime(okuyucu["next_due_date"]).ToString("dd.MM.yyyy")
                    });
                }
            }
        }

        ViewBag.SonEklenenler = sonEklenenler;
        ViewBag.YaklasanAsilar = yaklasanAsilar;
        
        return View(model);
    }

    private int GetCount(MySqlConnection baglanti, string sorgu)
    {
        using (var komut = new MySqlCommand(sorgu, baglanti))
        {
            var result = komut.ExecuteScalar();
            return result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }
    }
}