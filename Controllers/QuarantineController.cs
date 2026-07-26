using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using IlkBarinakProjem.Data;
using MySqlConnector;
using System;
using System.Collections.Generic;

namespace IlkBarinakProjem.Controllers
{
    [Authorize]
    public class QuarantineController : Controller
    {
        private readonly MySqlDb _db;

        public QuarantineController(MySqlDb db)
        {
            _db = db;
        }

        public IActionResult Index()
        {
            var liste = new List<dynamic>();

            using (var baglanti = _db.GetConnection())
            {
                baglanti.Open();
                string sorgu = @"
                    SELECT a.id, a.local_code, a.name, a.created_at, a.main_status,
                           a.health_status, a.risk_level,
                           s.name AS SpeciesName, b.name AS BreedName, k.name AS KennelName
                    FROM animals a
                    LEFT JOIN species s ON a.species_id = s.id
                    LEFT JOIN breeds b ON a.breed_id = b.id
                    LEFT JOIN kennels k ON a.current_kennel_id = k.id
                    WHERE a.deleted_at IS NULL AND a.main_status = 'KARANTINADA'
                    ORDER BY a.id DESC";

                using (var komut = new MySqlCommand(sorgu, baglanti))
                using (var okuyucu = komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                    {
                        liste.Add(new
                        {
                            Id = okuyucu["id"],
                            Code = okuyucu["local_code"].ToString(),
                            Name = okuyucu["name"] != DBNull.Value ? okuyucu["name"].ToString() : "İsimsiz",
                            Species = okuyucu["SpeciesName"] != DBNull.Value ? okuyucu["SpeciesName"].ToString() : "Belirtilmemiş",
                            Breed = okuyucu["BreedName"] != DBNull.Value ? okuyucu["BreedName"].ToString() : "Belirtilmemiş",
                            Kennel = okuyucu["KennelName"] != DBNull.Value ? okuyucu["KennelName"].ToString() : "Atanmadı",
                            Date = Convert.ToDateTime(okuyucu["created_at"]).ToString("dd.MM.yyyy"),
                            HealthStatus = okuyucu["health_status"].ToString(),
                            RiskLevel = okuyucu["risk_level"].ToString()
                        });
                    }
                }
            }

            return View(liste);
        }

        public IActionResult Rapor()
        {
            var liste = new List<dynamic>();

            using (var baglanti = _db.GetConnection())
            {
                baglanti.Open();
                string sorgu = @"
                    SELECT a.id, a.local_code, a.name, a.created_at, 
                           a.health_status, a.risk_level,
                           s.name AS SpeciesName, b.name AS BreedName, k.name AS KennelName
                    FROM animals a
                    LEFT JOIN species s ON a.species_id = s.id
                    LEFT JOIN breeds b ON a.breed_id = b.id
                    LEFT JOIN kennels k ON a.current_kennel_id = k.id
                    WHERE a.deleted_at IS NULL AND a.main_status = 'KARANTINADA'
                    ORDER BY a.id DESC";

                using (var komut = new MySqlCommand(sorgu, baglanti))
                using (var okuyucu = komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                    {
                        liste.Add(new
                        {
                            Code = okuyucu["local_code"].ToString(),
                            Name = okuyucu["name"] != DBNull.Value ? okuyucu["name"].ToString() : "İsimsiz",
                            Species = okuyucu["SpeciesName"] != DBNull.Value ? okuyucu["SpeciesName"].ToString() : "-",
                            Breed = okuyucu["BreedName"] != DBNull.Value ? okuyucu["BreedName"].ToString() : "-",
                            Kennel = okuyucu["KennelName"] != DBNull.Value ? okuyucu["KennelName"].ToString() : "-",
                            Date = Convert.ToDateTime(okuyucu["created_at"]).ToString("dd.MM.yyyy"),
                            HealthStatus = okuyucu["health_status"].ToString(),
                            RiskLevel = okuyucu["risk_level"].ToString()
                        });
                    }
                }
            }

            return View(liste);
        }
    }
}