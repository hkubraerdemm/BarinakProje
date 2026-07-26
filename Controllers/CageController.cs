using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using IlkBarinakProjem.Data;
using MySqlConnector;
using System;
using System.Collections.Generic;

namespace IlkBarinakProjem.Controllers;

[Authorize]
public class CageController : Controller
{
    private readonly MySqlDb _db;

    public CageController(MySqlDb db) 
    { 
        _db = db; 
    }

    public IActionResult Index(string arama = "", int sayfa = 1)
    {
        int pageSize = 50; 
        int skip = (sayfa - 1) * pageSize;
        int totalRecords = 0;

        var liste = new List<dynamic>();

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();

            string countSorgu = "SELECT COUNT(*) FROM animals a WHERE a.deleted_at IS NULL";
            if (!string.IsNullOrEmpty(arama)) {
                countSorgu += " AND (a.name LIKE @arama OR a.local_code LIKE @arama OR a.microchip_no LIKE @arama OR a.ear_tag LIKE @arama)";
            }

            using (var countKomut = new MySqlCommand(countSorgu, baglanti)) {
                if (!string.IsNullOrEmpty(arama)) {
                    countKomut.Parameters.AddWithValue("@arama", "%" + arama.Trim() + "%");
                }
                totalRecords = Convert.ToInt32(countKomut.ExecuteScalar());
            }

            string sorgu = @"SELECT a.id, a.name, a.local_code, s.name as Species, b.name as Breed, 
                             a.main_status as Status, a.created_at, a.current_kennel_id, k.name as KennelName
                             FROM animals a
                             LEFT JOIN species s ON a.species_id = s.id
                             LEFT JOIN breeds b ON a.breed_id = b.id
                             LEFT JOIN kennels k ON a.current_kennel_id = k.id
                             WHERE a.deleted_at IS NULL";

            if (!string.IsNullOrEmpty(arama)) {
                sorgu += " AND (a.name LIKE @arama OR a.local_code LIKE @arama OR a.microchip_no LIKE @arama OR a.ear_tag LIKE @arama)";
            }

            sorgu += " ORDER BY a.id DESC LIMIT @skip, @pageSize";

            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                if (!string.IsNullOrEmpty(arama)) {
                    komut.Parameters.AddWithValue("@arama", "%" + arama.Trim() + "%");
                }
                komut.Parameters.AddWithValue("@skip", skip);
                komut.Parameters.AddWithValue("@pageSize", pageSize);

                using (var okuyucu = komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                    {
                        liste.Add(new {
                            Id = okuyucu["id"],
                            Name = okuyucu["name"] != DBNull.Value ? okuyucu["name"].ToString() : "İsimsiz",
                            Code = okuyucu["local_code"].ToString(),
                            Species = okuyucu["Species"]?.ToString() ?? "-",
                            Breed = okuyucu["Breed"]?.ToString() ?? "-",
                            Status = okuyucu["Status"].ToString(),
                            KennelId = okuyucu["current_kennel_id"] != DBNull.Value ? Convert.ToInt32(okuyucu["current_kennel_id"]) : 0,
                            KennelName = okuyucu["KennelName"] != DBNull.Value ? okuyucu["KennelName"].ToString() : "Kafes Atanmamış",
                            DaysInShelter = (DateTime.Now - Convert.ToDateTime(okuyucu["created_at"])).Days
                        });
                    }
                }
            }

            var kafesler = new List<dynamic>();
            string kafesSorgu = "SELECT id, name FROM kennels"; 
            using (var komut = new MySqlCommand(kafesSorgu, baglanti))
            using (var okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    kafesler.Add(new { Id = okuyucu["id"], Name = okuyucu["name"].ToString() });
                }
            }
            ViewBag.TumKafesler = kafesler; 
        }

        ViewBag.Aranan = arama;
        ViewBag.SuAnkiSayfa = sayfa;
        ViewBag.ToplamSayfa = (int)Math.Ceiling((double)totalRecords / pageSize);
        ViewBag.ToplamKayit = totalRecords;

        return View(liste);
    }

    [HttpPost]
    public IActionResult KafesGuncelle(int animalId, int yeniKafesId, string yeniDurum)
    {
        if (animalId == 0) return RedirectToAction("Index"); // Güvenlik kontrolü

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = @"UPDATE animals 
                             SET current_kennel_id = @kafesId, 
                                 main_status = @durum 
                             WHERE id = @id";
            
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                if (yeniKafesId > 0)
                    komut.Parameters.AddWithValue("@kafesId", yeniKafesId);
                else
                    komut.Parameters.AddWithValue("@kafesId", DBNull.Value);
                    
                komut.Parameters.AddWithValue("@durum", yeniDurum.Trim());
                komut.Parameters.AddWithValue("@id", animalId);
                komut.ExecuteNonQuery();
            }
        }
        return RedirectToAction("Index");
    }

    public IActionResult Rapor()
    {
        var liste = new List<dynamic>();

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = @"
                SELECT 
                    a.id, a.local_code, a.name, a.main_status, a.created_at,
                    s.name AS SpeciesName, b.name AS BreedName,
                    k.name AS KennelName
                FROM animals a
                LEFT JOIN species s ON a.species_id = s.id
                LEFT JOIN breeds b ON a.breed_id = b.id
                LEFT JOIN kennels k ON a.current_kennel_id = k.id
                WHERE a.deleted_at IS NULL
                ORDER BY a.main_status ASC, a.created_at DESC";

            using (var komut = new MySqlCommand(sorgu, baglanti))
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
                        Status = okuyucu["main_status"].ToString(),
                        KennelName = okuyucu["KennelName"] != DBNull.Value ? okuyucu["KennelName"].ToString() : "Atanmamış",
                        DaysInShelter = (DateTime.Now - Convert.ToDateTime(okuyucu["created_at"])).Days,
                        GelisTarihi = Convert.ToDateTime(okuyucu["created_at"]).ToString("dd.MM.yyyy")
                    });
                }
            }
        }

        return View(liste);
    }
}