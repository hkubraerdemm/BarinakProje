using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using IlkBarinakProjem.Data;
using MySqlConnector;
using System.Security.Claims;
using System.Collections.Generic;
using System;
using System.Linq;

namespace IlkBarinakProjem.Controllers;

[Authorize]
public class ExaminationController : Controller
{
    private readonly MySqlDb _db;

    public ExaminationController(MySqlDb db)
    {
        _db = db;
    }

    public IActionResult Index(string arama)
    {
        var liste = new List<dynamic>();
        var hayvanlar = new List<dynamic>();

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();

            // 1. ANA ARAMA VE LİSTELEME (parazit_turu eklendi)
            string sorgu = @"
                SELECT he.*, a.name AS AnimalName, a.local_code AS AnimalCode, u.full_name AS VetName
                FROM health_examinations he
                JOIN animals a ON he.animal_id = a.id
                LEFT JOIN users u ON he.veterinarian_user_id = u.id
                WHERE he.deleted_at IS NULL ";

            if (!string.IsNullOrEmpty(arama))
            {
                sorgu += " AND (a.name LIKE @p OR a.local_code LIKE @p OR a.microchip_no LIKE @p OR a.ear_tag LIKE @p OR he.diagnosis LIKE @p) ";
            }
            sorgu += " ORDER BY he.examination_date DESC";

            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                if (!string.IsNullOrEmpty(arama)) komut.Parameters.AddWithValue("@p", "%" + arama + "%");
                
                using (var okuyucu = komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                    {
                        liste.Add(new {
                            Id = okuyucu["id"],
                            AnimalName = okuyucu["AnimalName"] != DBNull.Value ? okuyucu["AnimalName"].ToString() : "İsimsiz",
                            AnimalCode = okuyucu["AnimalCode"].ToString(),
                            ExamDate = Convert.ToDateTime(okuyucu["examination_date"]).ToString("dd.MM.yyyy HH:mm"),
                            ExamDateRaw = Convert.ToDateTime(okuyucu["examination_date"]).ToString("yyyy-MM-ddTHH:mm"),
                            VetName = okuyucu["VetName"] != DBNull.Value ? okuyucu["VetName"].ToString() : "Bilinmiyor",
                            Diagnosis = okuyucu["diagnosis"] != DBNull.Value ? okuyucu["diagnosis"].ToString() : "",
                            GeneralCondition = okuyucu["general_condition"] != DBNull.Value ? okuyucu["general_condition"].ToString() : "",
                            WeightKg = okuyucu["weight_kg"] != DBNull.Value ? okuyucu["weight_kg"].ToString() : "",
                            Temperature = okuyucu["temperature"] != DBNull.Value ? okuyucu["temperature"].ToString() : "",
                            Notes = okuyucu["notes"] != DBNull.Value ? okuyucu["notes"].ToString() : "",
                            NextControlDate = okuyucu["next_control_date"] != DBNull.Value ? Convert.ToDateTime(okuyucu["next_control_date"]).ToString("yyyy-MM-dd") : "",
                            // Parazit verisi aktarılıyor
                            ParazitTuru = okuyucu["parazit_turu"] != DBNull.Value ? okuyucu["parazit_turu"].ToString() : ""
                        });
                    }
                }
            }

            // 2. MODAL LİSTESİ: Hayvanların çip ve küpe bilgileri
            string hayvanSorgu = "SELECT id, local_code, name, microchip_no, ear_tag FROM animals WHERE deleted_at IS NULL ORDER BY created_at DESC";
            using (var komut2 = new MySqlCommand(hayvanSorgu, baglanti))
            {
                using (var okuyucu2 = komut2.ExecuteReader())
                {
                    while (okuyucu2.Read())
                    {
                        string name = okuyucu2["name"] != DBNull.Value ? okuyucu2["name"].ToString() : "İsimsiz";
                        string chip = okuyucu2["microchip_no"] != DBNull.Value ? $" | Çip: {okuyucu2["microchip_no"]}" : "";
                        string ear = okuyucu2["ear_tag"] != DBNull.Value ? $" | Küpe: {okuyucu2["ear_tag"]}" : "";

                        hayvanlar.Add(new {
                            Id = okuyucu2["id"],
                            Display = $"{okuyucu2["local_code"]} - {name}{chip}{ear}"
                        });
                    }
                }
            }
        }

        ViewBag.Arama = arama;
        ViewBag.Hayvanlar = hayvanlar;
        return View(liste);
    }

    [HttpPost]
    public IActionResult Ekle(int AnimalId, DateTime ExaminationDate, decimal? WeightKg, decimal? Temperature, string GeneralCondition, string Diagnosis, string Notes, DateTime? NextControlDate, bool ParazitYapildi, string ParazitTuru)
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
        int? vetUserId = string.IsNullOrEmpty(userIdClaim) ? null : int.Parse(userIdClaim);

        string kaydedilecekParazit = ParazitYapildi ? ParazitTuru : null;

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = @"INSERT INTO health_examinations 
                             (animal_id, examination_date, veterinarian_user_id, weight_kg, temperature, general_condition, diagnosis, notes, next_control_date, parazit_turu) 
                             VALUES (@animalId, @examDate, @vetId, @weight, @temp, @condition, @diagnosis, @notes, @nextDate, @parazit)";
                             
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@animalId", AnimalId);
                komut.Parameters.AddWithValue("@examDate", ExaminationDate);
                komut.Parameters.AddWithValue("@vetId", vetUserId.HasValue ? (object)vetUserId.Value : DBNull.Value);
                komut.Parameters.AddWithValue("@weight", WeightKg.HasValue ? (object)WeightKg.Value : DBNull.Value);
                komut.Parameters.AddWithValue("@temp", Temperature.HasValue ? (object)Temperature.Value : DBNull.Value);
                komut.Parameters.AddWithValue("@condition", string.IsNullOrWhiteSpace(GeneralCondition) ? (object)DBNull.Value : GeneralCondition.Trim());
                komut.Parameters.AddWithValue("@diagnosis", string.IsNullOrWhiteSpace(Diagnosis) ? (object)DBNull.Value : Diagnosis.Trim());
                komut.Parameters.AddWithValue("@notes", string.IsNullOrWhiteSpace(Notes) ? (object)DBNull.Value : Notes.Trim());
                komut.Parameters.AddWithValue("@nextDate", NextControlDate.HasValue ? (object)NextControlDate.Value : DBNull.Value);
                komut.Parameters.AddWithValue("@parazit", string.IsNullOrEmpty(kaydedilecekParazit) ? (object)DBNull.Value : kaydedilecekParazit);
                komut.ExecuteNonQuery();
            }
        }
        return RedirectToAction("Index");
    }

    // DÜZENLEME İŞLEMİ: Parazit bilgisi ile birlikte yeni kayıt oluşturur[cite: 7]
    [HttpPost]
    public IActionResult DuzenleKaydet(int Id, DateTime ExaminationDate, decimal? WeightKg, decimal? Temperature, string GeneralCondition, string Diagnosis, string Notes, DateTime? NextControlDate, bool ParazitYapildi, string ParazitTuru)
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
        int? vetUserId = string.IsNullOrEmpty(userIdClaim) ? null : int.Parse(userIdClaim);

        string kaydedilecekParazit = ParazitYapildi ? ParazitTuru : null;

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();

            int animalId = 0;
            string selectSorgu = "SELECT animal_id FROM health_examinations WHERE id = @id AND deleted_at IS NULL";
            using (var selectKomut = new MySqlCommand(selectSorgu, baglanti))
            {
                selectKomut.Parameters.AddWithValue("@id", Id);
                var result = selectKomut.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                {
                    animalId = Convert.ToInt32(result);
                }
            }

            if (animalId <= 0)
            {
                return RedirectToAction("Index");
            }

            string insertSorgu = @"INSERT INTO health_examinations 
                             (animal_id, examination_date, veterinarian_user_id, weight_kg, temperature, general_condition, diagnosis, notes, next_control_date, parazit_turu) 
                             VALUES (@animalId, @examDate, @vetId, @weight, @temp, @condition, @diagnosis, @notes, @nextDate, @parazit)";
                             
            using (var komut = new MySqlCommand(insertSorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@animalId", animalId);
                komut.Parameters.AddWithValue("@examDate", ExaminationDate);
                komut.Parameters.AddWithValue("@vetId", vetUserId.HasValue ? (object)vetUserId.Value : DBNull.Value);
                komut.Parameters.AddWithValue("@weight", WeightKg.HasValue ? (object)WeightKg.Value : DBNull.Value);
                komut.Parameters.AddWithValue("@temp", Temperature.HasValue ? (object)Temperature.Value : DBNull.Value);
                komut.Parameters.AddWithValue("@condition", string.IsNullOrWhiteSpace(GeneralCondition) ? (object)DBNull.Value : GeneralCondition.Trim());
                komut.Parameters.AddWithValue("@diagnosis", string.IsNullOrWhiteSpace(Diagnosis) ? (object)DBNull.Value : Diagnosis.Trim());
                komut.Parameters.AddWithValue("@notes", string.IsNullOrWhiteSpace(Notes) ? (object)DBNull.Value : Notes.Trim());
                komut.Parameters.AddWithValue("@nextDate", NextControlDate.HasValue ? (object)NextControlDate.Value : DBNull.Value);
                komut.Parameters.AddWithValue("@parazit", string.IsNullOrEmpty(kaydedilecekParazit) ? (object)DBNull.Value : kaydedilecekParazit);
                komut.ExecuteNonQuery();
            }
        }
        return RedirectToAction("Index");
    }

    [HttpGet]
    public IActionResult GetAnimalHistory(int animalId)
    {
        var history = new List<dynamic>();

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = @"
                SELECT examination_date, diagnosis, general_condition, parazit_turu, u.full_name AS VetName
                FROM health_examinations he
                LEFT JOIN users u ON he.veterinarian_user_id = u.id
                WHERE he.animal_id = @id AND he.deleted_at IS NULL
                ORDER BY he.examination_date DESC";

            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@id", animalId);
                using (var okuyucu = komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                    {
                        history.Add(new {
                            examDate = Convert.ToDateTime(okuyucu["examination_date"]).ToString("dd.MM.yyyy"),
                            diagnosis = okuyucu["diagnosis"] != DBNull.Value ? okuyucu["diagnosis"].ToString() : "Teşhis Girilmemiş",
                            condition = okuyucu["general_condition"] != DBNull.Value ? okuyucu["general_condition"].ToString() : "-",
                            vetName = okuyucu["VetName"] != DBNull.Value ? okuyucu["VetName"].ToString() : "Bilinmiyor",
                            parazitTuru = okuyucu["parazit_turu"] != DBNull.Value ? okuyucu["parazit_turu"].ToString() : ""
                        });
                    }
                }
            }
        }
        return Json(history);
    }
}