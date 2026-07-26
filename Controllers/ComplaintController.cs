using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using IlkBarinakProjem.Data;
using MySqlConnector;
using System;
using System.Collections.Generic;

namespace IlkBarinakProjem.Controllers;

[Authorize(Roles = "Yonetici,Veteriner,SahaEkibi,Personel")]
public class ComplaintController : Controller
{
    private readonly MySqlDb _db;

    public ComplaintController(MySqlDb db)
    {
        _db = db;
    }

    // 1. AKTİF LİSTELEME (Tamamlananlar ve İptal olanlar operasyon listesinden gizlenir)
    public IActionResult Index()
    {
        var liste = new List<dynamic>();

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            string sorgu = @"
                SELECT id, complaint_no, complainant_name, complainant_phone, 
                       complaint_type, location_text, status, created_at
                FROM complaints
                WHERE deleted_at IS NULL AND status NOT IN ('TAMAMLANDI', 'IPTAL')
                ORDER BY created_at DESC";

            using (var komut = new MySqlCommand(sorgu, baglanti))
            using (var okuyucu = komut.ExecuteReader())
            {
                while (okuyucu.Read())
                {
                    liste.Add(new
                    {
                        Id = okuyucu["id"],
                        ComplaintNo = okuyucu["complaint_no"].ToString(),
                        Name = okuyucu["complainant_name"] != DBNull.Value ? okuyucu["complainant_name"].ToString() : "İsimsiz",
                        Phone = okuyucu["complainant_phone"] != DBNull.Value ? okuyucu["complainant_phone"].ToString() : "-",
                        Type = okuyucu["complaint_type"].ToString().Replace("_", " "),
                        Location = okuyucu["location_text"] != DBNull.Value ? okuyucu["location_text"].ToString() : "Belirtilmemiş",
                        Status = okuyucu["status"].ToString(),
                        Date = Convert.ToDateTime(okuyucu["created_at"]).ToString("dd.MM.yyyy HH:mm")
                    });
                }
            }
        }

        return View(liste);
    }

    // 2. YENİ İHBAR EKLEME
    [HttpPost]
    public IActionResult YeniIhbarEkle(string ihbarEdenAdi, string ihbarEdenTelefon, string ihbarTuru, string konumText, string aciklama)
    {
        // 1. GÜVENLİK KONTROLÜ: Konum ve İhbar türü kesinlikle olmalı
        if (string.IsNullOrWhiteSpace(ihbarTuru) || string.IsNullOrWhiteSpace(konumText))
        {
            TempData["Hata"] = "İhbar Türü ve Konum bilgisi boş bırakılamaz!";
            return RedirectToAction("Index");
        }

        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();
            
            string noSorgu = "SELECT COUNT(*) FROM complaints";
            int sayi = 1;
            using (var noKomut = new MySqlCommand(noSorgu, baglanti))
            {
                sayi = Convert.ToInt32(noKomut.ExecuteScalar()) + 1;
            }
            string ihbarNo = $"IHB-{DateTime.Now.Year}-{sayi.ToString("D6")}";

            string insertSorgu = @"
                INSERT INTO complaints (complaint_no, complainant_name, complainant_phone, complaint_type, description, location_text, status, created_at)
                VALUES (@no, @name, @phone, @type, @desc, @loc, 'YENI', NOW())";

            using (var komut = new MySqlCommand(insertSorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@no", ihbarNo);
                komut.Parameters.AddWithValue("@name", string.IsNullOrEmpty(ihbarEdenAdi) ? "Bilinmiyor" : ihbarEdenAdi.Trim());
                komut.Parameters.AddWithValue("@phone", string.IsNullOrEmpty(ihbarEdenTelefon) ? "-" : ihbarEdenTelefon.Trim());
                komut.Parameters.AddWithValue("@type", string.IsNullOrEmpty(ihbarTuru) ? "DIGER" : ihbarTuru);
                komut.Parameters.AddWithValue("@desc", string.IsNullOrEmpty(aciklama) ? (object)DBNull.Value : aciklama.Trim());
                komut.Parameters.AddWithValue("@loc", string.IsNullOrEmpty(konumText) ? "Belirtilmemiş" : konumText.Trim());
                komut.ExecuteNonQuery();
            }
        }

        return RedirectToAction("Index");
    }

    // 3. SAHA İŞLEMİ KAYDETME (Enum kısıtlamalarına tam uygun güvenli kayıt)
    [HttpPost]
    public IActionResult SahaIslemiKaydet(int complaintId, string yeniDurum, string sahaSonucu, string onDurumBilgisi)
    {
        using (var baglanti = _db.GetConnection())
        {
            baglanti.Open();

            // Sadece complaints tablosunun kabul ettiği geçerli enum değerlerini güncelliyoruz
            string updateSorgu = "UPDATE complaints SET status = @status, updated_at = NOW() WHERE id = @id";
            using (var komut = new MySqlCommand(updateSorgu, baglanti))
            {
                komut.Parameters.AddWithValue("@status", string.IsNullOrEmpty(yeniDurum) ? "YENI" : yeniDurum);
                komut.Parameters.AddWithValue("@id", complaintId);
                komut.ExecuteNonQuery();
            }

            // Saha işlem sonucunu ve notları field_operations tablosuna log olarak kaydediyoruz
            if (!string.IsNullOrEmpty(sahaSonucu) || !string.IsNullOrEmpty(onDurumBilgisi))
            {
                string insertLogSorgu = @"
                    INSERT INTO field_operations (complaint_id, operation_date, result, notes, created_at) 
                    VALUES (@cId, NOW(), @result, @notes, NOW())";
                
                using (var komutLog = new MySqlCommand(insertLogSorgu, baglanti))
                {
                    komutLog.Parameters.AddWithValue("@cId", complaintId);
                    komutLog.Parameters.AddWithValue("@result", string.IsNullOrEmpty(sahaSonucu) ? "YERINDE_MUDAHALE" : sahaSonucu);
                    komutLog.Parameters.AddWithValue("@notes", string.IsNullOrEmpty(onDurumBilgisi) ? (object)DBNull.Value : onDurumBilgisi.Trim());
                    komutLog.ExecuteNonQuery();
                }
            }
        }
        
        return RedirectToAction("Index");
    }
}