  using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System;
 public class SettingsController : Controller
{
    // Değişken tanımlarını buraya ekliyoruz
    private static string _shelterName = "Ottimo Barınak";
    private static string _phone = "0541 843 11 17";
    private static string _email = "admin@ottimo.com";
    private static string _address = "Merkez,Çanakkale";
    private static int _capacity = 150;
    private static int _stockLimit = 20;
    
    private static string _currentTheme = "Açık Tema"; 

    public IActionResult Index()
    {
        ViewBag.ShelterName = _shelterName;
        ViewBag.Phone = _phone;
        ViewBag.Email = _email;
        ViewBag.Address = _address;
        ViewBag.Capacity = _capacity;
        ViewBag.StockLimit = _stockLimit;
        
        // View tarafında temanın seçili gelmesi için ViewBag'e ekliyoruz
        ViewBag.Theme = _currentTheme;
        
        return View();
    }
    
    // ... Kaydet metodun zaten alttadır, ona dokunmana gerek yok.

    [HttpPost]
    public IActionResult Kaydet(string ShelterName, string Phone, string Email, string Address, int Capacity, int StockLimit, string Theme)
    {
        _shelterName = ShelterName;
        _phone = Phone;
        _email = Email;
        _address = Address;
        _capacity = Capacity;
        _stockLimit = StockLimit;
        
        // Tema seçimini de hafızaya alıyoruz
        _currentTheme = Theme; 

        TempData["SuccessMessage"] = "Sistem ayarları başarıyla güncellendi!";
        return RedirectToAction("Index");
    }
}