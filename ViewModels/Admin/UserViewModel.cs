namespace Virtual_Sweing_Unit_Web_Based.ViewModels.Admin
{
    public class UserViewModel
    {
        public string EmpId { get; set; }
        public string EmpName { get; set; }
        public List<string> Roles { get; set; } = new();
    }
}
