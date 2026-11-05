// Models/ViewModels/CmtOfflineViewModel.cs
using CMT_Offline_Testing.Models.DTOs;

namespace CMT_Offline_Testing.Models.ViewModels
{
    public class CmtOfflineViewModel
    {

        public DateTime OfflineDate { get; set; }
        public TimeSpan OfflineTime { get; set; }
        public bool AutoTagPrevious { get; set; }
        public BundleInfoDto CurrentBundle { get; set; }
    }
}