namespace RentalEquipmentSystem.Models;

public class UserSession
{
    public int Id { get; init; }
    public string Login { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public int RoleId { get; init; }
    public string RoleName { get; init; } = string.Empty;

    public bool IsAdmin => RoleId == 1;
    public bool IsOperator => RoleId == 2;
    public bool CanManageEquipment => RoleId == 1 || RoleId == 2;
}

public class EquipmentItem
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public decimal DailyRate { get; init; }
    public int Quantity { get; init; }
    public string Description { get; init; } = string.Empty;
    public bool IsAvailable { get; init; }
}

public class RentalRecord
{
    public int Id { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string EquipmentName { get; init; } = string.Empty;
    public DateTime StartDate { get; init; }
    public DateTime EndDate { get; init; }
    public decimal TotalCost { get; init; }
    public string Status { get; init; } = string.Empty;
}
