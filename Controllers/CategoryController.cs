using Microsoft.AspNetCore.Mvc;
using IlkBarinakProjem.Data;
using MySqlConnector;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;

namespace IlkBarinakProjem.Controllers;

[Authorize]
public class CategoryController : Controller
{
    private readonly MySqlDb _db;

    public CategoryController(MySqlDb db) 
    { 
        _db = db; 
    }

    public IActionResult Index(string arama)
    {
        var liste = new List<dynamic>();

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            
            // Sadece Köpek (species_id = 1) ırklarını listeliyoruz
            string sorgu = @"
                SELECT 
                    b.id AS BreedId,
                    b.name AS BreedName,
                    (SELECT COUNT(*) FROM animals a WHERE a.breed_id = b.id AND a.deleted_at IS NULL) AS AnimalCount
                FROM breeds b
                WHERE b.species_id = 1 AND b.is_active = 1 ";

            // Arama kutusu doluysa filtreliyoruz
            if (!string.IsNullOrWhiteSpace(arama))
            {
                sorgu += " AND b.name LIKE @arama ";
            }

            sorgu += " ORDER BY b.name ASC";
                
            using (var komut = new MySqlCommand(sorgu, baglanti))
            {
                if (!string.IsNullOrWhiteSpace(arama))
                {
                    komut.Parameters.AddWithValue("@arama", "%" + arama.Trim() + "%");
                }

                using (var okuyucu = komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                    {
                        liste.Add(new {
                            BreedId = okuyucu["BreedId"],
                            BreedName = okuyucu["BreedName"].ToString(),
                            Count = Convert.ToInt32(okuyucu["AnimalCount"])
                        });
                    }
                }
            }
        }

        ViewBag.Arama = arama;
        return View(liste);
    }

    // YENİ IRK EKLEME METODU (Artık formdan sadece Köpek için ID=1 gelecek)
    [HttpPost]
    public IActionResult IrkEkle(int speciesId, string breedName)
    {
        if (speciesId > 0 && !string.IsNullOrWhiteSpace(breedName))
        {
            using (var baglanti = _db.GetConnection())
            {
                baglanti.Open();
                string sorgu = "INSERT INTO breeds (species_id, name) VALUES (@sid, @name)";
                using (var komut = new MySqlCommand(sorgu, baglanti))
                {
                    komut.Parameters.AddWithValue("@sid", speciesId);
                    komut.Parameters.AddWithValue("@name", breedName.Trim());
                    komut.ExecuteNonQuery();
                }
            }
        }
        return RedirectToAction("Index");
    }
}