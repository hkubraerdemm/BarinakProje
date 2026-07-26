using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using IlkBarinakProjem.Data;
using MySqlConnector;
using System.Collections.Generic;
using System;

namespace IlkBarinakProjem.Controllers;

[Authorize]
public class AdoptionController : Controller
{
    private readonly MySqlDb _db;
    public AdoptionController(MySqlDb db) { _db = db; }

    public IActionResult Index()
    {
        var hayvanlar = new List<dynamic>();
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            // Sadece sahiplendirilebilir veya barınaktaki hayvanları çekiyoruz
            string sorgu = "SELECT id, local_code, name FROM animals WHERE deleted_at IS NULL AND main_status != 'SAHIPLENDIRILDI'";
            using (var komut = new MySqlCommand(sorgu, baglanti))
            using (var okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    hayvanlar.Add(new {
                        Id = okuyucu["id"],
                        Code = okuyucu["local_code"].ToString(),
                        Name = okuyucu["name"] != DBNull.Value ? okuyucu["name"].ToString() : "İsimsiz"
                    });
                }
            }
        }
        ViewBag.HayvanListesi = hayvanlar;
        return View();
    }

    [HttpPost]
    public IActionResult Kaydet(string AdopterName, string Phone, string Address, long AnimalId)
    {
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            using (var transaction = baglanti.BeginTransaction())
            {
                try
                {
                    // 1. Sahipleniciyi kaydet
                    string insertAdopter = "INSERT INTO adopters (full_name, phone, address) VALUES (@name, @phone, @addr)";
                    long adopterId = 0;
                    using (var cmdAdopter = new MySqlCommand(insertAdopter, baglanti, transaction))
                    {
                        cmdAdopter.Parameters.AddWithValue("@name", AdopterName);
                        cmdAdopter.Parameters.AddWithValue("@phone", Phone);
                        cmdAdopter.Parameters.AddWithValue("@addr", Address);
                        cmdAdopter.ExecuteNonQuery();
                        adopterId = cmdAdopter.LastInsertedId;
                    }

                    // 2. Başvuruyu ONAYLANDI olarak kaydet
                    string insertApp = "INSERT INTO adoption_applications (animal_id, adopter_id, status, application_date) VALUES (@anId, @adId, 'ONAYLANDI', CURDATE())";
                    using (var cmdApp = new MySqlCommand(insertApp, baglanti, transaction))
                    {
                        cmdApp.Parameters.AddWithValue("@anId", AnimalId);
                        cmdApp.Parameters.AddWithValue("@adId", adopterId);
                        cmdApp.ExecuteNonQuery();
                    }

                    // 3. Hayvanı sahiplenildi olarak işaretle
                    string sqlUpdate = "UPDATE animals SET main_status = 'SAHIPLENDIRILDI', adoption_status = 'SAHIPLENDIRILDI' WHERE id = @id";
                    using (var cmdAnimal = new MySqlCommand(sqlUpdate, baglanti, transaction))
                    {
                        cmdAnimal.Parameters.AddWithValue("@id", AnimalId);
                        cmdAnimal.ExecuteNonQuery();
                    }

                    transaction.Commit();
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    Console.WriteLine("KAYIT HATASI: " + ex.Message); 
                    return StatusCode(500, "Kayıt sırasında hata oluştu: " + ex.Message);
                }
            }
        }
        return Ok();
    }

    public IActionResult Sahiplenilenler()
    {
        var liste = new List<dynamic>();
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            // Doğru hayvanın çekilmesi için başvuru tablosundaki animal_id ile animals tablosunun id'si birebir eşleştirildi[cite: 8, 9]
            string sorgu = @"SELECT aa.application_date, a.local_code, a.name AS AnimalName, ad.full_name AS AdopterName
                             FROM adoption_applications aa
                             JOIN animals a ON aa.animal_id = a.id
                             JOIN adopters ad ON aa.adopter_id = ad.id
                             WHERE aa.status = 'ONAYLANDI' AND aa.deleted_at IS NULL
                             ORDER BY aa.application_date DESC";
            
            using (var komut = new MySqlCommand(sorgu, baglanti))
            using (var okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    liste.Add(new {
                        Date = okuyucu["application_date"] != DBNull.Value ? Convert.ToDateTime(okuyucu["application_date"]).ToString("yyyy-MM-dd") : "-",
                        AnimalCode = okuyucu["local_code"] != DBNull.Value ? okuyucu["local_code"].ToString() : "Bilinmiyor",
                        AnimalName = okuyucu["AnimalName"] != DBNull.Value ? okuyucu["AnimalName"].ToString() : "İsimsiz",
                        AdopterName = okuyucu["AdopterName"] != DBNull.Value ? okuyucu["AdopterName"].ToString() : "Bilinmiyor"
                    });
                }
            }
        }
        return View(liste);
    }

    public IActionResult KaraListe() 
    { 
        return View(); 
    }
    [HttpGet]
public IActionResult GetHayvanDetayForAdoption(int id)
{
    using (var baglanti = _db.GetConnection())
    {
        baglanti.Open();
        string sorgu = @"
            SELECT a.name, s.name AS SpeciesName, b.name AS BreedName, a.sex, a.estimated_age_text, a.color, a.distinctive_marks, a.microchip_no, a.ear_tag 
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
                    // Eşkal için renk ve belirgin izleri birleştiriyoruz
                    string appearance = okuyucu["color"]?.ToString() + " " + okuyucu["distinctive_marks"]?.ToString();
                    
                    // Mikroçip yoksa küpe numarasını alıyoruz
                    string chipOrTag = okuyucu["microchip_no"]?.ToString();
                    if (string.IsNullOrWhiteSpace(chipOrTag)) 
                    {
                        chipOrTag = okuyucu["ear_tag"]?.ToString();
                    }

                    return Json(new {
                        species = okuyucu["SpeciesName"]?.ToString(),
                        breed = okuyucu["BreedName"]?.ToString(),
                        sex = okuyucu["sex"]?.ToString(),
                        age = okuyucu["estimated_age_text"]?.ToString(),
                        appearance = appearance.Trim(),
                        microchip = chipOrTag
                    });
                }
            }
        }
    }
    return Json(null);
}
}