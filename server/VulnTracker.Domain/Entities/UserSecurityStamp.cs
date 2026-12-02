namespace VulnTracker.Domain.Entities;

public class UserSecurityStamp
{
    public string KeycloakSubject { get; set; } = "";  
    public int RoleVersion { get; set; } = 1;           
}
