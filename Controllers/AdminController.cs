using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Virtual_Sweing_Unit_Web_Based.Data;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Authorization;
using Virtual_Sweing_Unit_Web_Based.ViewModels.Admin;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IAuthorizationRepository _repo;

        public AdminController(IAuthorizationRepository repo) => _repo = repo;

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index(int page = 1, int pageSize = 10, string search = "")
        {
            var (usersPage, totalCount) = await _repo.GetUsersPaginatedAsync(page, pageSize, search);
            var empIds = usersPage.Select(u => u.EMPID).Distinct().ToList();
            var rolesDict = await _repo.GetUserRolesByEmpIdsAsync(empIds);

            var userViewModels = usersPage.Select(user => new UserViewModel
            {
                EmpId = user.EMPID,
                EmpName = user.EMPNAME,
                Roles = rolesDict.TryGetValue(user.EMPID, out var roles)
                            ? roles.Select(r => r.ROLE_NAME).ToList()
                            : new List<string>()
            }).ToList();

            var model = new PaginatedList<UserViewModel>(userViewModels, totalCount, page, pageSize);
            return View(model);
        }

        //[HttpGet]
        //public async Task<IActionResult> ManageRoles(string empId)
        //{
        //    var user = await _repo.GetUserByEmpIdAsync(empId);
        //    if (user == null) return NotFound();

        //    var allRoles = await _repo.GetAllRolesAsync();
        //    var assignedRoles = await _repo.GetUserRolesByEmpIdAsync(empId);

        //    var model = new ManageUserRolesViewModel
        //    {
        //        EmpId = user.EMPID,
        //        EmpName = user.EMPNAME,
        //        AllRoles = allRoles,
        //        AssignedRoleIds = assignedRoles.Select(r => r.ROLE_ID).ToList()
        //    };

        //    return View(model);
        //}
        [HttpGet]
        public async Task<IActionResult> ManageRoles(string empId)
        {
            var user = await _repo.GetUserByEmpIdAsync(empId);
            if (user == null) return NotFound();

            var allRoles = await _repo.GetAllRolesAsync();
            var assignedRoles = await _repo.GetUserRolesByEmpIdAsync(empId);
            var allPermissions = await _repo.GetAllPermissionsAsync();
            var userPermIds = await _repo.GetUserPermIdsAsync(empId);

            var model = new ManageUserRolesViewModel
            {
                EmpId = user.EMPID,
                EmpName = user.EMPNAME,
                AllRoles = allRoles,
                AssignedRoleIds = assignedRoles.Select(r => r.ROLE_ID).ToList(),
                AllPermissions = allPermissions,
                AssignedPermIds = userPermIds
            };

            return View(model);
        }


        [HttpPost]
        public async Task<IActionResult> AssignRole(string empId, string roleId)
        {
            await _repo.AssignRoleToUserAsync(empId, roleId);
            return RedirectToAction("ManageRoles", new { empId });
        }

        //[HttpGet]
        //public async Task<IActionResult> ManageRolePermissions(string roleId)
        //{
        //    var allPerms = await _repo.GetAllPermissionsAsync();
        //    var rolePerms = await _repo.GetRolePermissionsAsync(roleId); // add this repo method, mirrors GetUserRolesByEmpIdAsync

        //    var model = new ManageRolePermissionsViewModel
        //    {
        //        RoleId = roleId,
        //        AllPermissions = allPerms,               // group by MODULE_1 in the view
        //        AssignedPermIds = rolePerms.Select(p => p.PERM_ID).ToList()
        //    };
        //    return View(model);
        //}

        [HttpPost]
        public async Task<IActionResult> AssignPermission(string empId, string permId)
        {
            await _repo.AssignPermissionToUserAsync(empId, permId);
            return RedirectToAction("ManageRoles", new { empId });
        }

        [HttpPost]
        public async Task<IActionResult> RemovePermission(string empId, string permId)
        {
            await _repo.RemovePermissionFromUserAsync(empId, permId);
            return RedirectToAction("ManageRoles", new { empId });
        }

        
        [HttpPost]
        public async Task<IActionResult> RemoveRole(string empId, string roleId)
        {
            await _repo.RemoveRoleFromUserAsync(empId, roleId);
            return RedirectToAction("ManageRoles", new { empId });
        }
    }
}
