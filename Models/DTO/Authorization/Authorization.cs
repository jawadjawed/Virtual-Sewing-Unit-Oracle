namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Authorization
{
    public class Authorization
    {

    }
    public class UserDto
    {
        public string EMPID { get; set; }
        public string EMPNAME { get; set; }
        public string PASSWORD_HASH { get; set; }
        public string ISACTIVE { get; set; }
    }

    public class RoleDto
    {
        public string ROLE_ID { get; set; }
        public string ROLE_NAME { get; set; }
    }

    public class PermissionDto
    {
        public string PERM_ID { get; set; }
        public string PERM_NAME { get; set; }
        public string MODULE_1 { get; set; }
    }
}
