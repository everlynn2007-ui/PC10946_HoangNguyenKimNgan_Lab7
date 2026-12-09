using System.ComponentModel.DataAnnotations;

namespace GameApi.DTOs;

public record ClassResponse(
    int Id,
    string Name,
    int BaseHp,
    int BaseAttack,
    int BaseDefense,
    int HpPerLevel,
    int AttackPerLevel,
    int DefensePerLevel);

public record AccountMeResponse(
    int Id,
    string Username,
    string Role,
    string AccountCode,
    int Balance,
    DateTime CreatedAt);

public class ChangePasswordRequest
{
    [Required(ErrorMessage = "Mật khẩu hiện tại là bắt buộc")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu mới là bắt buộc")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu mới phải từ 6 đến 100 ký tự")]
    public string NewPassword { get; set; } = string.Empty;
}

public record TopupPackageResponse(
    int Id,
    string Name,
    int Price,
    int Xu,
    int BonusXu,
    int TotalXu);

public record TopupOrderResponse(
    int Id,
    int PackageId,
    string PackageName,
    int Amount,
    int XuReceived,
    string TransferContent,
    string Status,
    string? Note,
    DateTime CreatedAt,
    DateTime? ProcessedAt);

public record AdminTopupResponse(
    int Id,
    int AccountId,
    string Username,
    string AccountCode,
    int PackageId,
    string PackageName,
    int Amount,
    int XuReceived,
    string TransferContent,
    string Status,
    string? Note,
    DateTime CreatedAt,
    DateTime? ProcessedAt);

public record AdminAccountResponse(
    int Id,
    string Username,
    string Role,
    string AccountCode,
    int Balance,
    int CharacterCount,
    DateTime CreatedAt);

public record AdminCharacterResponse(
    int Id,
    string Name,
    int ClassId,
    string ClassName,
    int Level,
    int Hp,
    int Attack,
    int Defense,
    int AccountId,
    string OwnerUsername);

public class CreateTopupRequest
{
    [Required(ErrorMessage = "Gói nạp là bắt buộc")]
    public int PackageId { get; set; }
}

public class RejectTopupRequest
{
    [Required(ErrorMessage = "Lý do từ chối là bắt buộc")]
    [StringLength(255, MinimumLength = 3, ErrorMessage = "Lý do từ chối phải từ 3 đến 255 ký tự")]
    public string Note { get; set; } = string.Empty;
}
