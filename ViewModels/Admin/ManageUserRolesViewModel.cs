using Virtual_Sweing_Unit_Web_Based.Models.DTO.Authorization;

namespace Virtual_Sweing_Unit_Web_Based.ViewModels.Admin
{
    public class ManageUserRolesViewModel
    {
        public string EmpId { get; set; } = "";
        public string EmpName { get; set; } = "";
        public List<RoleDto> AllRoles { get; set; } = new();
        public List<string> AssignedRoleIds { get; set; } = new();

        public List<PermissionDto> AllPermissions { get; set; } = new();
        public List<string> AssignedPermIds { get; set; } = new();  // this user's perm ids, not per-role
    }
}
