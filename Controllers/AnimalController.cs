using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using IlkBarinakProjem.Data;
using MySqlConnector;
using System;
using System.Collections.Generic;

namespace IlkBarinakProjem.Controllers;

[Authorize]
public class AnimalController : Controller
{
    private readonly MySqlDb _db;

    public AnimalController(MySqlDb db) 
    { 
        _db = db; 
    }

    // 1. LİSTELEME VE ARAMA
    public IActionResult Index(string arama)
    {
        var liste = new List<dynamic>();

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            
            string sorgu = @"
                SELECT 
                    a.id, a.local_code, a.name, s.name AS SpeciesName, 
                    b.name AS BreedName, a.sex, a.main_status 
                FROM animals a
                LEFT JOIN species s ON a.species_id = s.id
                LEFT JOIN breeds b ON a.breed_id = b.id
                WHERE a.deleted_at IS NULL ";

            if (!string.IsNullOrEmpty(arama))
            {
                sorgu += " AND (a.local_code LIKE @p OR a.microchip_no LIKE @p OR a.name LIKE @p) ";
            }

            sorgu += " ORDER BY a.created_at DESC";
                
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                if (!string.IsNullOrEmpty(arama))
                {
                    komut.Parameters.AddWithValue("@p", "%" + arama + "%");
                }

                using (var okuyucu = komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                    {
                        liste.Add(new {
                            Id = okuyucu["id"],
                            Code = okuyucu["local_code"].ToString(),
                            Name = okuyucu["name"] != DBNull.Value ? okuyucu["name"].ToString() : "İsimsiz",
                            Species = okuyucu["SpeciesName"] != DBNull.Value ? okuyucu["SpeciesName"].ToString() : "-",
                            Breed = okuyucu["BreedName"] != DBNull.Value ? okuyucu["BreedName"].ToString() : "-",
                            Sex = okuyucu["sex"].ToString(),
                            Status = okuyucu["main_status"].ToString()
                        });
                    }
                }
            }
        }
        
        ViewBag.Arama = arama;
        return View(liste);
    }

    // 2. YENİ KAYIT MODAL POST İŞLEMİ (AKILLI IRK KONTROLÜ)
    [HttpPost]
    public IActionResult Ekle(long SpeciesId, long? BreedId, string NewBreed, string Name, string Sex, string MicrochipNo, string EarTag, string HealthStatus, string RiskLevel, decimal? WeightKg, string EstimatedAgeText, DateTime IntakeDate, string Notes, string MainStatus)
    {
        // 1. GÜVENLİK KONTROLÜ: Zorunlu alanlar boş geçilmiş mi?
        if (SpeciesId == 0 || string.IsNullOrWhiteSpace(Sex) || string.IsNullOrWhiteSpace(MainStatus))
        {
            TempData["Hata"] = "Lütfen Tür, Cinsiyet ve Durum gibi zorunlu alanları doldurunuz!";
            return RedirectToAction("Index");
        }

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();

            long finalSpeciesId = SpeciesId == 0 ? 1 : SpeciesId;
            long? finalBreedId = BreedId;

            // KULLANICI LİSTEDEN SEÇTİĞİ VEYA YENİ YAZDIĞI METİN (NewBreed) ÜZERİNDEN İŞLEM
            if (!string.IsNullOrWhiteSpace(NewBreed))
            {
                string kontrolSorgu = "SELECT id FROM breeds WHERE species_id = @sId AND name = @bName LIMIT 1";
                using (var kontrolKomut = new MySqlCommand(kontrolSorgu, baglanti))
                {
                    kontrolKomut.Parameters.AddWithValue("@sId", finalSpeciesId);
                    kontrolKomut.Parameters.AddWithValue("@bName", NewBreed.Trim());
                    object existingId = kontrolKomut.ExecuteScalar();

                    if (existingId != null)
                    {
                        finalBreedId = Convert.ToInt64(existingId);
                    }
                    else
                    {
                        string breedInsertSorgu = "INSERT INTO breeds (species_id, name, is_active, created_at) VALUES (@sId, @bName, 1, NOW()); SELECT LAST_INSERT_ID();";
                        using (var breedKomut = new MySqlCommand(breedInsertSorgu, baglanti))
                        {
                            breedKomut.Parameters.AddWithValue("@sId", finalSpeciesId);
                            breedKomut.Parameters.AddWithValue("@bName", NewBreed.Trim());
                            
                            object insertedId = breedKomut.ExecuteScalar();
                            if (insertedId != null)
                            {
                                finalBreedId = Convert.ToInt64(insertedId);
                            }
                        }
                    }
                }
            }
            
            string localCode = "HB-" + DateTime.Now.Year + "-" + new Random().Next(1000, 9999);

            string sorgu = @"INSERT INTO animals 
                             (local_code, species_id, breed_id, name, sex, main_status, microchip_no, ear_tag, health_status, risk_level, weight_kg, estimated_age_text, intake_date, notes, created_at) 
                             VALUES (@code, @species, @breed, @name, @sex, @status, @chip, @ear, @health, @risk, @weight, @age, @intake, @notes, @created)";
                             
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@code", localCode);
                komut.Parameters.AddWithValue("@species", finalSpeciesId); 
                komut.Parameters.AddWithValue("@breed", finalBreedId.HasValue && finalBreedId.Value > 0 ? (object)finalBreedId.Value : DBNull.Value);
                komut.Parameters.AddWithValue("@name", string.IsNullOrWhiteSpace(Name) ? (object)DBNull.Value : Name.Trim());
                komut.Parameters.AddWithValue("@sex", string.IsNullOrWhiteSpace(Sex) ? "BILINMIYOR" : Sex);
                komut.Parameters.AddWithValue("@status", string.IsNullOrWhiteSpace(MainStatus) ? "BARINAKTA" : MainStatus);
                komut.Parameters.AddWithValue("@chip", string.IsNullOrWhiteSpace(MicrochipNo) ? (object)DBNull.Value : MicrochipNo.Trim());
                komut.Parameters.AddWithValue("@ear", string.IsNullOrWhiteSpace(EarTag) ? (object)DBNull.Value : EarTag.Trim());
                komut.Parameters.AddWithValue("@health", string.IsNullOrWhiteSpace(HealthStatus) ? "BILINMIYOR" : HealthStatus);
                komut.Parameters.AddWithValue("@risk", string.IsNullOrWhiteSpace(RiskLevel) ? "NORMAL" : RiskLevel);
                komut.Parameters.AddWithValue("@weight", WeightKg.HasValue ? (object)WeightKg.Value : DBNull.Value);
                komut.Parameters.AddWithValue("@age", string.IsNullOrWhiteSpace(EstimatedAgeText) ? (object)DBNull.Value : EstimatedAgeText.Trim());
                komut.Parameters.AddWithValue("@intake", IntakeDate == default(DateTime) ? DateTime.Now.Date : IntakeDate);
                komut.Parameters.AddWithValue("@notes", string.IsNullOrWhiteSpace(Notes) ? (object)DBNull.Value : Notes.Trim());
                komut.Parameters.AddWithValue("@created", DateTime.Now);
                
                komut.ExecuteNonQuery();
            }
        }
        
        return RedirectToAction("Index");
    }

    // 3. DETAY GÖRÜNTÜLEME SAYFASI
    public IActionResult Detay(int id)
    {
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = @"
                SELECT 
                    a.*, 
                    s.name AS SpeciesName, 
                    b.name AS BreedName
                FROM animals a
                LEFT JOIN species s ON a.species_id = s.id
                LEFT JOIN breeds b ON a.breed_id = b.id
                WHERE a.id = @id";
                
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@id", id);
                using (var okuyucu = komut.ExecuteReader())
                {
                    if (okuyucu.Read())
                    {
                        var model = new {
                            Id = okuyucu["id"],
                            Code = okuyucu["local_code"].ToString(),
                            Name = okuyucu["name"] != DBNull.Value ? okuyucu["name"].ToString() : "İsimsiz",
                            Species = okuyucu["SpeciesName"] != DBNull.Value ? okuyucu["SpeciesName"].ToString() : "Belirtilmemiş",
                            Breed = okuyucu["BreedName"] != DBNull.Value ? okuyucu["BreedName"].ToString() : "Belirtilmemiş",
                            Sex = okuyucu["sex"].ToString(),
                            Status = okuyucu["main_status"].ToString(),
                            MicrochipNo = okuyucu["microchip_no"] != DBNull.Value ? okuyucu["microchip_no"].ToString() : "Yok",
                            EarTag = okuyucu["ear_tag"] != DBNull.Value ? okuyucu["ear_tag"].ToString() : "Yok",
                            HealthStatus = okuyucu["health_status"] != DBNull.Value ? okuyucu["health_status"].ToString() : "Belirtilmemiş",
                            RiskLevel = okuyucu["risk_level"] != DBNull.Value ? okuyucu["risk_level"].ToString() : "Normal",
                            Notes = okuyucu["notes"] != DBNull.Value ? okuyucu["notes"].ToString() : "Bu hayvana ait henüz bir not girilmemiş.",
                            CreatedAt = Convert.ToDateTime(okuyucu["created_at"]).ToString("dd.MM.yyyy")
                        };
                        return View(model);
                    }
                }
            }
        }
        return RedirectToAction("Index"); 
    }

    // 4. DÜZENLEME SAYFASI
    public IActionResult Duzenle(int id)
    {
        return View();
    }

    // 5. MODAL ÜZERİNDEN HIZLI DÜZENLEME KAYIT
    [HttpPost]
    public IActionResult DuzenleKaydet(int Id, string Name, string MainStatus)
    {
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = "UPDATE animals SET name = @name, main_status = @status WHERE id = @id";
            
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@id", Id);
                komut.Parameters.AddWithValue("@name", string.IsNullOrWhiteSpace(Name) ? (object)DBNull.Value : Name.Trim());
                komut.Parameters.AddWithValue("@status", MainStatus);
                komut.ExecuteNonQuery();
            }
        }
        return RedirectToAction("Index");
    }

    // 6. CANLI ARAMA
    [HttpGet]
    public IActionResult AraHayvanCanli(string q)
    {
        var liste = new List<dynamic>();
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = @"
                SELECT a.id, a.local_code, a.name, s.name AS SpeciesName, b.name AS BreedName, a.sex, a.main_status 
                FROM animals a
                LEFT JOIN species s ON a.species_id = s.id
                LEFT JOIN breeds b ON a.breed_id = b.id
                WHERE a.deleted_at IS NULL 
                AND (a.name LIKE @q OR a.local_code LIKE @q OR a.microchip_no LIKE @q OR a.ear_tag LIKE @q)
                LIMIT 50";

            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@q", "%" + q + "%");
                using (var okuyucu = komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                    {
                        liste.Add(new {
                            id = okuyucu["id"],
                            code = okuyucu["local_code"].ToString(),
                            name = okuyucu["name"] != DBNull.Value ? okuyucu["name"].ToString() : "İsimsiz",
                            species = okuyucu["SpeciesName"]?.ToString() ?? "-",
                            breed = okuyucu["BreedName"]?.ToString() ?? "-",
                            sex = okuyucu["sex"].ToString(),
                            status = okuyucu["main_status"].ToString()
                        });
                    }
                }
            }
        }
        return Json(liste);
    }

    // 7. AJAX İLE SEÇİLEN TÜRE GÖRE IRKLARI GETİR (YENİ EKLENEN)
    [HttpGet]
    public IActionResult GetIrklarByTur(long speciesId)
    {
        string turAdi = "";
        switch (speciesId)
        {
            case 1: turAdi = "KÖPEK"; break;
            case 2: turAdi = "KEDİ"; break;
            case 3: turAdi = "KUŞ"; break;
            case 4: turAdi = "TAVŞAN"; break;
            case 5: turAdi = "ÇİFTLİK"; break;
        }

        var liste = new List<dynamic>();
        if (!string.IsNullOrEmpty(turAdi))
        {
            using (var baglanti = _db.GetConnection())
            {
                baglanti.Open();
                string sorgu = "SELECT irk_adi FROM irklar WHERE tur = @tur ORDER BY irk_adi ASC";
                using (var komut = new MySqlCommand(sorgu, baglanti))
                {
                    komut.Parameters.AddWithValue("@tur", turAdi);
                    using (var okuyucu = komut.ExecuteReader())
                    {
                        while (okuyucu.Read())
                        {
                            liste.Add(new
                            {
                                id = okuyucu["irk_adi"].ToString(),
                                text = okuyucu["irk_adi"].ToString()
                            });
                        }
                    }
                }
            }
        }
        return Json(liste);
    }
    // 8. AJAX İLE HAYVANIN SAĞLIK GEÇMİŞİNİ GETİR (YENİ EKLENEN)
    [HttpGet]
    public IActionResult GetSaglikGecmisi(int id)
    {
        var muayeneler = new List<dynamic>();
        var asilar = new List<dynamic>();
        var operasyonlar = new List<dynamic>();

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();

            // 1. Muayeneleri Çek
            string sorguMuayene = "SELECT examination_date, diagnosis, notes, next_control_date FROM health_examinations WHERE animal_id = @id ORDER BY examination_date DESC";
            using (var komut = new MySqlCommand(sorguMuayene, baglanti))
            {
                komut.Parameters.AddWithValue("@id", id);
                using (var okuyucu = komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                    {
                        muayeneler.Add(new {
                            Tarih = okuyucu["examination_date"] != DBNull.Value ? Convert.ToDateTime(okuyucu["examination_date"]).ToString("dd.MM.yyyy HH:mm") : "-",
                            Teshis = okuyucu["diagnosis"]?.ToString() ?? "-",
                            Notlar = okuyucu["notes"]?.ToString() ?? "-",
                            SonrakiKontrol = okuyucu["next_control_date"] != DBNull.Value ? Convert.ToDateTime(okuyucu["next_control_date"]).ToString("dd.MM.yyyy") : "-"
                        });
                    }
                }
            }

            // 2. Aşıları Çek (Hem vaccinations hem de vaccines tablolarını kapsayacak şekilde birleştirildi)
            string sorguAsi = @"
                SELECT vaccine_name, applied_date AS tarih, next_due_date, notes FROM vaccinations WHERE animal_id = @id
                UNION
                SELECT vaccine_name, application_date AS tarih, next_due_date, notes FROM vaccines WHERE animal_id = @id
                ORDER BY tarih DESC";

            using (var komut = new MySqlCommand(sorguAsi, baglanti))
            {
                komut.Parameters.AddWithValue("@id", id);
                using (var okuyucu = komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                    {
                        asilar.Add(new {
                            AsiAdi = okuyucu["vaccine_name"]?.ToString() ?? "-",
                            UygulamaTarihi = okuyucu["tarih"] != DBNull.Value ? Convert.ToDateTime(okuyucu["tarih"]).ToString("dd.MM.yyyy") : "-",
                            GelecekAsiTarihi = okuyucu["next_due_date"] != DBNull.Value ? Convert.ToDateTime(okuyucu["next_due_date"]).ToString("dd.MM.yyyy") : "-",
                            Notlar = okuyucu["notes"]?.ToString() ?? "-"
                        });
                    }
                }
            }

            // 3. Operasyonları Çek
            string sorguOperasyon = "SELECT operation_date, status, operation_notes FROM sterilizations WHERE animal_id = @id ORDER BY operation_date DESC";
            using (var komut = new MySqlCommand(sorguOperasyon, baglanti))
            {
                komut.Parameters.AddWithValue("@id", id);
                using (var okuyucu = komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                    {
                        operasyonlar.Add(new {
                            Tarih = okuyucu["operation_date"] != DBNull.Value ? Convert.ToDateTime(okuyucu["operation_date"]).ToString("dd.MM.yyyy") : "-",
                            Durum = okuyucu["status"]?.ToString() ?? "-",
                            Notlar = okuyucu["operation_notes"]?.ToString() ?? "-"
                        });
                    }
                }
            }
        }

        return Json(new { muayeneler = muayeneler, asilar = asilar, operasyonlar = operasyonlar });
    }
}