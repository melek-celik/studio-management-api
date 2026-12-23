using System.ComponentModel.DataAnnotations;

namespace StudioManagement.DTOs;

public record LookupDto(int Id, string Name);
public record TrainerFeeDto(int TrainerId, decimal HourlyFee, string Currency);

public class TrainerFeeRequest
{
    [Required(ErrorMessage = "Saatlik ücret zorunludur.")]
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Ücret 0 ile 1000000 arasında olmalıdır.")]
    public decimal? HourlyFee { get; set; }
}

// Salon ve ders türü ekleme gövdesi: { "name": "Salon 4" }
public class NamedRequest
{
    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad 2-100 karakter olmalıdır.")]
    public string Name { get; set; } = "";
}

// Eğitmen ekleme gövdesi: { "name": "Elif", "hourlyFee": 600 }
public class TrainerRequest
{
    [Required(ErrorMessage = "Eğitmen adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Eğitmen adı 2-100 karakter olmalıdır.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Saatlik ücret zorunludur.")]
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Ücret 0 ile 1000000 arasında olmalıdır.")]
    public decimal? HourlyFee { get; set; }
}
