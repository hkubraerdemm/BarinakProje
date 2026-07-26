using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using IlkBarinakProjem.Data;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Linq;

namespace IlkBarinakProjem.Controllers;

[Authorize]
public class VaccineController : Controller
{
    private readonly MySqlDb _db;

    public VaccineController(MySqlDb db) 
    { 
        _db = db; 
    }

    public IActionResult Index(string search)
    {
        var list = new List<dynamic>();
        var asiListesi = new List<string>();

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();

            string asiSorgu = "SELECT asi_adi FROM asi_tanimlari ORDER BY asi_adi ASC";
            using (var komutAsi = new MySqlCommand(asiSorgu, baglanti))
            using (var readerAsi = komutAsi.ExecuteReader())
            {
                while (readerAsi.Read()) { asiListesi.Add(readerAsi["asi_adi"].ToString()); }
            }

            string aramaDegeri = string.IsNullOrEmpty(search) ? "%" : "%" + search + "%";
            
            string sorgu = @"SELECT v.id, v.vaccine_name, v.applied_date, v.next_due_date, a.name, a.local_code, u.full_name AS VetName
                             FROM vaccinations v 
                             JOIN animals a ON v.animal_id = a.id 
                             LEFT JOIN users u ON v.veterinarian_user_id = u.id
                             WHERE (a.microchip_no LIKE @s OR a.ear_tag LIKE @s OR @s = '%') AND v.deleted_at IS NULL
                             ORDER BY v.next_due_date ASC";
            
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@s", aramaDegeri);
                using (var okuyucu = komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                    {
                        list.Add(new {
                            Id = okuyucu["id"],
                            Name = okuyucu["name"] != DBNull.Value ? okuyucu["name"].ToString() : "İsimsiz",
                            Code = okuyucu["local_code"],
                            Vaccine = okuyucu["vaccine_name"],
                            Date = okuyucu["applied_date"] != DBNull.Value ? Convert.ToDateTime(okuyucu["applied_date"]).ToShortDateString() : "-",
                            Next = okuyucu["next_due_date"] != DBNull.Value ? Convert.ToDateTime(okuyucu["next_due_date"]).ToShortDateString() : "-",
                            VetName = okuyucu["VetName"] != DBNull.Value ? okuyucu["VetName"].ToString() : "Bilinmiyor"
                        });
                    }
                }
            }
        }
        
        ViewBag.AsiListesi = asiListesi;
        ViewBag.Search = search;
        return View(list);
    }

    [HttpPost]
    public IActionResult Ekle(int AnimalId, string VaccineName, DateTime ApplicationDate, double Siklik, string Notes)
    {
        int gunEkle = (int)(Siklik * 365);
        DateTime NextDueDate = ApplicationDate.AddDays(gunEkle);

        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
        int? vetUserId = string.IsNullOrEmpty(userIdClaim) ? null : int.Parse(userIdClaim);

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = @"
                INSERT INTO vaccinations (animal_id, vaccine_name, applied_date, next_due_date, notes, veterinarian_user_id, created_at) 
                VALUES (@animalId, @vaccineName, @appDate, @dueDate, @notes, @vetId, NOW())";

            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@animalId", AnimalId);
                komut.Parameters.AddWithValue("@vaccineName", VaccineName);
                komut.Parameters.AddWithValue("@appDate", ApplicationDate);
                komut.Parameters.AddWithValue("@dueDate", NextDueDate);
                komut.Parameters.AddWithValue("@notes", string.IsNullOrEmpty(Notes) ? (object)DBNull.Value : Notes.Trim());
                komut.Parameters.AddWithValue("@vetId", vetUserId.HasValue ? (object)vetUserId.Value : DBNull.Value);
                
                komut.ExecuteNonQuery();
            }
        }

        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult AsiTanimEkle(string YeniAsiAdi)
    {
        if (!string.IsNullOrWhiteSpace(YeniAsiAdi))
        {
            using (var baglanti = _db.GetConnection())
            {
                baglanti.Open();
                string sorgu = "INSERT IGNORE INTO asi_tanimlari (asi_adi) VALUES (@asiAdi)";
                using (var komut = new MySqlCommand(sorgu, baglanti))
                {
                    komut.Parameters.AddWithValue("@asiAdi", YeniAsiAdi.Trim());
                    komut.ExecuteNonQuery();
                }
            }
        }
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult DurumGuncelle(int id, string durum)
    {
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = "UPDATE vaccinations SET deleted_at = NOW() WHERE id = @id";
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@id", id);
                komut.ExecuteNonQuery();
            }
        }

        return RedirectToAction("Index");
    }

    [HttpGet]
    public IActionResult AraHayvanCanli(string q)
    {
        var sonuclar = new List<dynamic>();
        
        if (string.IsNullOrWhiteSpace(q) || q.Length < 2) return Json(sonuclar); 

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = @"
                SELECT id, local_code, name, microchip_no, ear_tag 
                FROM animals 
                WHERE deleted_at IS NULL 
                  AND (local_code LIKE @q OR name LIKE @q OR microchip_no LIKE @q OR ear_tag LIKE @q)
                LIMIT 20";

            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@q", "%" + q + "%");
                using (var okuyucu = komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                    {
                        string name = okuyucu["name"] != DBNull.Value ? okuyucu["name"].ToString() : "İsimsiz";
                        string chip = okuyucu["microchip_no"] != DBNull.Value ? $" | Çip: {okuyucu["microchip_no"]}" : "";
                        string ear = okuyucu["ear_tag"] != DBNull.Value ? $" | Küpe: {okuyucu["ear_tag"]}" : "";

                        sonuclar.Add(new {
                            value = okuyucu["id"].ToString(),
                            text = $"{okuyucu["local_code"]} - {name}{chip}{ear}"
                        });
                    }
                }
            }
        }
        return Json(sonuclar);
    }
}