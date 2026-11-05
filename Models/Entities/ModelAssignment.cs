// Models/Entities/ModelAssignment.cs
using Virtual_Sweing_Unit_Web_Based.Models.Entities;

public class ModelAssignment
{
    public int AssignmentId { get; set; }
    public int ModelMasterId { get; set; }
    public int LineId {  get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public string? EndReason { get; set; }  // NEW PROPERTY

    public ModelMaster? ModelMaster { get; set; }
    public Line? Line { get; set; }
}