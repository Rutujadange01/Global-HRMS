namespace TECHNOSYNCERP.Models
{
    public class Employee
    {
    }
    namespace TECHNOSYNCERP.Models
    {
        public class LeaveApplication
        {
            public int ID { get; set; }
            public int CompanyID { get; set; }
            public int LeaveID { get; set; }
            public int UserID { get; set; }
            public string FromDate { get; set; }
            public string Todate { get; set; }
            public decimal LeaveDays { get; set; }
            public string Reason { get; set; }
            public string LeaveType { get; set; }  // Add this property - 'H' for Half Day, 'F' for Full Day
            public int? ApprovedBy { get; set; }
            public string Approveddate { get; set; }
            public string Rejecteddate { get; set; }
            public int IsActive { get; set; } = 1;
            public int CreatedByUId { get; set; }
            public string CreatedByUName { get; set; }
            public DateTime CreatedDate { get; set; }
            public int UpdatedByUId { get; set; }
            public string UpdatedByUName { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public string Status { get; set; }
            public string Remark { get; set; }
        }
        public class WorkRequestModel
        {
            public int? ID { get; set; }
            public int? UserID { get; set; }
            public string? UserName { get; set; }
            public string? request_type { get; set; }
            public string? Request_Date { get; set; }
            public string? Reason { get; set; }
            public string? WFH_FromDate { get; set; }
            public string? WFH_ToDate { get; set; }
            public int? Days { get; set; }
            public string? Overtime_FromDate { get; set; }
            public string? Overtime_FromTime { get; set; }
            public string? Overtime_ToTime { get; set; }
            public string? Status { get; set; }
            public string? Approved_By { get; set; }
            public string? Approved_Date { get; set; }
            public string? Rejection_Reason { get; set; }
            public DateTime? CreatedDate { get; set; }
            public int CreatedByUId { get; set; }
            public string? CreatedByUName { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public int UpdatedByUId { get; set; }
            public string? UpdatedByUName { get; set; }
        }
        public class LeaveApplication1
        {
            public int? ID { get; set; }
            public int? CompanyID { get; set; }
            public int? LeaveID { get; set; }
            public int? UserID { get; set; }
            public DateTime? FromDate { get; set; }
            public DateTime? Todate { get; set; }
            public decimal? LeaveDays { get; set; }
            public string? Reason { get; set; }
            public string? LeaveType { get; set; }
            public DateTime? Rejecteddate { get; set; }
            public int? ApprovedBy { get; set; }
            public DateTime? Approveddate { get; set; }
            public string? IsActive { get; set; }
            public string? Status { get; set; }
            public string? Remark { get; set; }
            public string? UpdatedByUName { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public DateTime? CreatedDate { get; set; }
            public int CreatedByUId { get; set; }
            public int UpdatedByUId { get; set; }
            public string? CreatedByUName { get; set; }
        }
        public class ShiftRequest
        {
            public int ID { get; set; }
            public string? Current_ShiftID { get; set; }
            public string? Requested_ShiftID { get; set; }
            public int? UserID { get; set; }
            public string? Reason { get; set; }
            public string? Rejection_Reason { get; set; }
            public string? Approved_By { get; set; }
            public string? Approved_Date { get; set; }
            public string? FromDate { get; set; }
            public string? ToDate { get; set; }
            public string? Status { get; set; }
            public string? UpdatedByUName { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public DateTime? CreatedDate { get; set; }
            public int CreatedByUId { get; set; }
            public int UpdatedByUId { get; set; }
            public string? CreatedByUName { get; set; }
        }
        public class EClaimsWithAttachmentsPayload
        {
            public ExpenseClaims FormData { get; set; }
            public List<AttachmentModel> Attachments { get; set; }


        }
        public class ExpenseClaims
        {
            public int? ID { get; set; }
            public int CompanyID { get; set; }
            public int UserID { get; set; }
            public string? Expense_Desc { get; set; }
            public DateTime? Claim_Date { get; set; }
            public DateTime? Expense_Date { get; set; }
            public string? Description { get; set; }
            public string? Category { get; set; }
            public string? Project { get; set; }
            public string? Client_Name { get; set; }
            public string? Location { get; set; }
            public decimal? Total_Amount { get; set; }
            public string? Payment_Mode { get; set; }
            public DateTime? Payment_Date { get; set; }
            public string? Bank_Name { get; set; }
            public string? Account_Number { get; set; }
            public string? Status { get; set; }
            public int? Approved_By { get; set; }
            public DateTime? Approved_Date { get; set; }
            public string? Rejection_Reason { get; set; }
            public string? Payment_Status { get; set; }
            public string? Processed_By { get; set; }
            public DateTime? Processed_Date { get; set; }
            public string? Payment_Reference { get; set; }

            public string? UpdatedByUName { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public DateTime? CreatedDate { get; set; }
            public int CreatedByUId { get; set; }
            public int UpdatedByUId { get; set; }
            public string? CreatedByUName { get; set; }
        }
        public class AttachmentModel
        {
            public int AttachmentID { get; set; }
            public int UserId { get; set; }
            public int DocEntry { get; set; }
            public int CompanyID { get; set; }
            public string OBJType { get; set; }
            public string Image { get; set; }

            public string CreatedByUId { get; set; }
            public string CreatedByUName { get; set; }
            public DateTime CreatedDate { get; set; }

            public string UpdatedByUId { get; set; }
            public string UpdatedByUName { get; set; }
            public DateTime UpdatedDate { get; set; }
        }
        public class HelpdeskTicket
        {
            public int? TicketID { get; set; }

            public int? UserID { get; set; }
            public int? CompanyID { get; set; }
            public string? TicketNumber { get; set; }
            public string? Category { get; set; }
            public string? SubCategory { get; set; }
            public string? Priority { get; set; }
            public string? Subject { get; set; }
            public string? Description { get; set; }
            public string? Cancellation_Reason { get; set; }
            public int? AssignedTo { get; set; }

            public DateTime? AssignedDate { get; set; }
            public string? Resolution { get; set; }
            public int? ResolvedBy { get; set; }
            public int? ApprovedBy { get; set; }
            public string? Status { get; set; }
            public int? ClosedBy { get; set; }
            public DateTime? ResolvedDate { get; set; }
            public DateTime? Approveddate { get; set; }
            public DateTime? ClosedDate { get; set; }
            public int? EmployeeRating { get; set; }
            public string? EmployeeFeedback { get; set; }
            public int? SLAHours { get; set; }
            public string? SLABreach { get; set; }
            public int? ReopenedCount { get; set; }
            public DateTime? LastReopenedDate { get; set; }
            public string? ReopenedReason { get; set; }
            public string? IsActive { get; set; }

            public string? UpdatedByUName { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public DateTime? CreatedDate { get; set; }
            public int CreatedByUId { get; set; }
            public int UpdatedByUId { get; set; }
            public string? CreatedByUName { get; set; }
        }
        public class AssetDeployment
        {
            public int? DeploymentID { get; set; }
            public int? CompanyID { get; set; }
            public int? BranchID { get; set; }
            public int? AssetID { get; set; }
            public string? AssetName { get; set; }
            public int? UserID { get; set; }
            public string? FullName { get; set; }
            public int? DepartmentID { get; set; }
            public DateTime? DeploymentDate { get; set; }
            public int? DeployedByUserID { get; set; }
            public string? ExpectedReturnDate { get; set; }
            public string? ActualReturnDate { get; set; }

            public string? DeploymentStatus { get; set; }
            public string? Status { get; set; }
            public string? AssetConditionAtDeployment { get; set; }
            public string? AssetConditionAtReturn { get; set; }

            public int? ApprovedByID { get; set; }
            public string? ApprovalDate { get; set; }
            public string? Remarks { get; set; }
            public string? ReturnReason { get; set; }
            public string? DamageRemarks { get; set; }

            public string? UpdatedByUName { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public DateTime? CreatedDate { get; set; }
            public int CreatedByUId { get; set; }
            public int UpdatedByUId { get; set; }
            public string? CreatedByUName { get; set; }
        }
        public class StatusUpdateModel
        {
            public int DeploymentID { get; set; }
            public string Status { get; set; }
        }
        public class SelfPerformance
        {
            public int? SkillPID { get; set; }
            public int? UserID { get; set; }
            public int? CompanyID { get; set; }
            public string? SkillName { get; set; }
            public string? SkillCategoryName { get; set; }
            public string? SkillLevelName { get; set; }

            public DateTime? AssessmentDate { get; set; }

            public int? AssessedByUserID { get; set; }
            public bool? IsApproved { get; set; }
            public bool? IsActive { get; set; }
            public decimal? PerformanceScore { get; set; }
            public decimal? ProjectCompletionRate { get; set; }
            public decimal? QualityRating { get; set; }
            public decimal? ProductivityScore { get; set; }
            public decimal? EfficiencyRating { get; set; }
            public decimal? TimelinessScore { get; set; }
            public string? ReviewPeriod { get; set; }
            public int? ReviewYear { get; set; }
            public int? SkillProficiencyYears { get; set; }
            public string? Certifications { get; set; }
            public string? ProjectsWorked { get; set; }
            public string? ManagerRemarks { get; set; }
            public string? SelfRemarks { get; set; }
            public string? ImprovementAreas { get; set; }

            public string? UpdatedByUName { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public DateTime? CreatedDate { get; set; }
            public int CreatedByUId { get; set; }
            public int UpdatedByUId { get; set; }
            public string? CreatedByUName { get; set; }
        }
        public class UserMaster
        {
            public int UserID { get; set; }
            public string FullName { get; set; }
            public string Email { get; set; }
            public string Image { get; set; }
            public string MobileNo { get; set; }
            public DateTime? DOB { get; set; }
            public string Gender { get; set; }
            public string BloodGroup { get; set; }
            public string AdharNo { get; set; }
            public string PanNo { get; set; }
            public string UANNo { get; set; }
            public string Location { get; set; }
        }

    }

}
