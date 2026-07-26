namespace IlkBarinakProjem.Models;

public class Animal
{
    public long Id { get; set; }
    public string? LocalCode { get; set; }
    public string? Name { get; set; }
    public string? Sex { get; set; }
    public string? MainStatus { get; set; }
    
    // Yeni eklenen detaylı alanlar
    public long SpeciesId { get; set; }
    public string? MicrochipNo { get; set; }
    public DateTime? IntakeDate { get; set; }
    public string? Color { get; set; }
    public decimal? WeightKg { get; set; }
    public string? EstimatedAgeText { get; set; }
    public string? HealthStatus { get; set; }
    public string? SterilizationStatus { get; set; }
    public string? RiskLevel { get; set; }
    public string? DistinctiveMarks { get; set; }
    public string? Notes { get; set; }
    // Yeni eklenen Küpe ve Irk alanları
    public string? EarTag { get; set; } 
    public long? BreedId { get; set; }
    public string? NewBreed { get; set; } // Arayüzde "+" butonuna basılıp yazılan yeni ırkı tutmak için
}