namespace TECHNOSYNCERP.Models
{
    public class Attendence
    {
    }
    public class EmployeeOuting

    {

        public int? OutPassID { get; set; }

        public int? CompanyID { get; set; }

        public int? UserID { get; set; }

        public string? OutDate { get; set; }

        public string? PassType { get; set; }

        public string? Reason { get; set; }

        public string? OutTime { get; set; }

        public string? ExpInTime { get; set; }

        public string? ActOutTime { get; set; }

        public string? ActInTime { get; set; }

        public string? ApprovedBy { get; set; }

        public string? Approveddate { get; set; }

        public string? Status { get; set; }

        public string? IsForOffice { get; set; }

        public string? ApprRemark { get; set; }

        public string? UpdatedByUName { get; set; }

        public DateTime? UpdatedDate { get; set; }

        public DateTime? CreatedDate { get; set; }

        public int CreatedByUId { get; set; }

        public int UpdatedByUId { get; set; }

        public string? CreatedByUName { get; set; }

    }

    public class AttendanceCorrection
    {
        public int? ID { get; set; }

        public int? UserID { get; set; }
        public string? Original_Date { get; set; }
        public string? Correction_Date { get; set; }

        public string? correction_type { get; set; }
        public string? Added_CheckIn { get; set; }
        public string? Added_CheckOut { get; set; }
        public string? Requested_CheckIn { get; set; }
        public string? Requested_CheckOut { get; set; }
        public string? Reason { get; set; }
        public string? Rejection_Reason { get; set; }

        public string? Approved_By { get; set; }
        public string? Approved_Date { get; set; }

        public string? Status { get; set; }

        public string? UpdatedByUName { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int CreatedByUId { get; set; }
        public int UpdatedByUId { get; set; }
        public string? CreatedByUName { get; set; }
    }
    public class Emp_CancelleaveRequests
    {
        public int CLRID { get; set; }
        public int ID { get; set; }
        public int UserId { get; set; }
        public string Cancellation_Reason { get; set; }
        public string Status { get; set; }
        public string Approved_By { get; set; }
        public DateTime? Approved_Date { get; set; }
        public string UserFullName { get; set; }
        public string? UpdatedByUName { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int CreatedByUId { get; set; }
        public int UpdatedByUId { get; set; }
        public string? CreatedByUName { get; set; }
    }
    public class MissPunch
    {
        public int? ID { get; set; }

        public int? UserID { get; set; }
        public string? MissPunch_Date { get; set; }
        public string? MissPunch_type { get; set; }
        public string? Requested_Time { get; set; }
        public string? Reason { get; set; }
        public string? Approved_By { get; set; }
        public string? Approved_Date { get; set; }

        public string? Status { get; set; }

        public string? UpdatedByUName { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int CreatedByUId { get; set; }
        public int UpdatedByUId { get; set; }
        public string? CreatedByUName { get; set; }
    }
}
