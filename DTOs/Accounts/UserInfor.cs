namespace api.DTOs.Accounts;

public class UserInfor
{
    public string Id { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;     // ← thêm dòng này
    // thêm fields cần
}