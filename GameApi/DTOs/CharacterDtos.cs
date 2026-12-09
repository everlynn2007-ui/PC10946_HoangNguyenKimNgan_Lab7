using System.ComponentModel.DataAnnotations;

namespace GameApi.DTOs;

public class CreateCharacterRequest
{
    [Required(ErrorMessage = "Tên linh thú là bắt buộc")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Tên linh thú phải từ 2 đến 50 ký tự")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Lớp nhân vật là bắt buộc")]
    public int ClassId { get; set; }
}

public class UpdateCharacterRequest
{
    [Required(ErrorMessage = "Tên linh thú là bắt buộc")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Tên linh thú phải từ 2 đến 50 ký tự")]
    public string Name { get; set; } = string.Empty;
}

public record CharacterResponse(
    int Id,
    string Name,
    int ClassId,
    string ClassName,
    int Level,
    int Hp,
    int Attack,
    int Defense,
    int AccountId);
