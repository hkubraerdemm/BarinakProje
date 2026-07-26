using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using IlkBarinakProjem.Data;
using MySqlConnector;
using System.Security.Claims;
using System;
using System.Collections.Generic;
using System.Linq;

namespace IlkBarinakProjem.Controllers;

[Authorize]
public class SterilizationController : Controller
{
    private readonly MySqlDb _db;
    public SterilizationController(MySqlDb db) { _db = db; }

    public IActionResult Index(string arama)
    {
        var liste = new List<dynamic>();
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = @"SELECT s.id, s.operation_date, s.planned_date, s.status, a.id AS AnimalId, 
                             a.name AS AnimalName, a.local_code AS AnimalCode, a.sex AS AnimalSex,
                             u.full_name AS VetName
                             FROM sterilizations s
                             JOIN animals a ON s.animal_id = a.id
                             LEFT JOIN users u ON s.veterinarian_user_id = u.id
                             WHERE s.deleted_at IS NULL ";
            
            if (!string.IsNullOrEmpty(arama)) sorgu += " AND (a.name LIKE @p OR a.local_code LIKE @p) ";
            sorgu += " ORDER BY s.id DESC";

            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                if (!string.IsNullOrEmpty(arama)) komut.Parameters.AddWithValue("@p", "%" + arama + "%");
                using (var okuyucu = komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                    {
                        var opDate = okuyucu["operation_date"] != DBNull.Value ? (DateTime?)okuyucu["operation_date"] : null;
                        var planDate = okuyucu["planned_date"] != DBNull.Value ? (DateTime?)okuyucu["planned_date"] : null;
                        var gorunenTarih = opDate ?? planDate ?? DateTime.Now;

                        liste.Add(new {
                            Id = okuyucu["id"],
                            AnimalId = okuyucu["AnimalId"],
                            AnimalName = okuyucu["AnimalName"]?.ToString() ?? "İsimsiz",
                            AnimalCode = okuyucu["AnimalCode"].ToString(),
                            AnimalSex = okuyucu["AnimalSex"].ToString(),
                            OpDate = gorunenTarih.ToString("yyyy-MM-dd HH:mm"),
                            OpDateRaw = gorunenTarih.ToString("yyyy-MM-ddTHH:mm"),
                            Status = okuyucu["status"].ToString(),
                            VetName = okuyucu["VetName"]?.ToString() ?? "Bilinmiyor"
                        });
                    }
                }
            }
        }
        return View(liste);
    }

    [HttpPost]
    public IActionResult Ekle(int AnimalId, DateTime? OperationDate, string Status)
    {
        // Veteriner (kullanıcı) ID'sini string yerine güvenli int formatında alıyoruz
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
        int? vetUserId = string.IsNullOrEmpty(userIdClaim) ? null : int.Parse(userIdClaim);
        
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = (Status == "PLANLANDI") 
                ? "INSERT INTO sterilizations (animal_id, planned_date, status, veterinarian_user_id) VALUES (@a, @d, @s, @v)"
                : "INSERT INTO sterilizations (animal_id, operation_date, status, veterinarian_user_id) VALUES (@a, @d, @s, @v)";
            
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@a", AnimalId);
                komut.Parameters.AddWithValue("@d", OperationDate.HasValue ? (object)OperationDate.Value : DBNull.Value);
                komut.Parameters.AddWithValue("@s", Status);
                komut.Parameters.AddWithValue("@v", vetUserId.HasValue ? (object)vetUserId.Value : DBNull.Value);
                komut.ExecuteNonQuery();
            }
        }
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult DuzenleKaydet(int Id, DateTime? OperationDate, string Status)
    {
        // Düzenlemeyi yapan Veterinerin (kullanıcının) ID'sini yakalıyoruz
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
        int? vetUserId = string.IsNullOrEmpty(userIdClaim) ? null : int.Parse(userIdClaim);

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            // Veteriner ID'si güncelleme sorgusuna eklendi
            string sorgu = (Status == "PLANLANDI")
                ? "UPDATE sterilizations SET planned_date = @d, status = @s, veterinarian_user_id = @v WHERE id = @id"
                : "UPDATE sterilizations SET operation_date = @d, status = @s, veterinarian_user_id = @v WHERE id = @id";
            
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@id", Id);
                komut.Parameters.AddWithValue("@d", OperationDate.HasValue ? (object)OperationDate.Value : DBNull.Value);
                komut.Parameters.AddWithValue("@s", Status);
                komut.Parameters.AddWithValue("@v", vetUserId.HasValue ? (object)vetUserId.Value : DBNull.Value);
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
            string sorgu = "SELECT id, local_code, name, microchip_no FROM animals WHERE deleted_at IS NULL AND (local_code LIKE @q OR name LIKE @q OR microchip_no LIKE @q) LIMIT 20";

            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@q", "%" + q + "%");
                using (var okuyucu = komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                    {
                        sonuclar.Add(new { value = okuyucu["id"].ToString(), text = $"{okuyucu["local_code"]} - {okuyucu["name"]}" });
                    }
                }
            }
        }
        return Json(sonuclar);
    }
}