using System.ComponentModel.DataAnnotations;
using TECHNOSYNCERP.Models;

namespace TECHNOSYNCERP.Models
{
    public class Master
    {
    }
    public class SalaryComponent
    {
        public string SalaryComponentId { get; set; }
        public int? CompanyID { get; set; }
        public int? BranchID { get; set; }
        public string ComponentCode { get; set; }
        public string ComponentName { get; set; }
        public string ComponentType { get; set; }
        public string CalculationType { get; set; }
        public decimal? DefaultValue { get; set; }
        public string IsTaxable { get; set; }
        public decimal? TaxExemptionLimit { get; set; }
        public string IsPFApplicable { get; set; }
        public string IsESIApplicable { get; set; }
        public string IsPartOfCTC { get; set; }
        public string IsPartOfGross { get; set; }
        public int? PriorityOrder { get; set; }
        public string IsEditable { get; set; }
        public string IsVisibleToEmployee { get; set; }
        public string IsMandatory { get; set; }
        public string PrintName { get; set; }
        public string ApplicableFor { get; set; }
        public string DependentOnComponentId { get; set; }
        public decimal? MinimumAmount { get; set; }
        public decimal? MaximumAmount { get; set; }
        public string FormulaExpression { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public string IsActive { get; set; }


        // Audit fields
        public string CreatedByUId { get; set; }
        public string CreatedByUName { get; set; }
        public DateTime CreatedDate { get; set; }
        public string UpdatedByUId { get; set; }
        public string UpdatedByUName { get; set; }
        public DateTime UpdatedDate { get; set; }
    }
    public class SalaryStatusUpdate
    {
        public int? ID { get; set; }
        public string Status { get; set; }
        public string Remark { get; set; }
        public int? EmployeePayrollId { get; set; }
        public string EmployeeStatus { get; set; }
        public string Remarks { get; set; }
    }
    public class CounMaster

    {

        public int? Coun_Id { get; set; }

        public string Code { get; set; }

        public string Name { get; set; }

        public string IsActive { get; set; }   // 'Y' / 'N'

        public int CretedByUId { get; set; }

        public string CretedByUName { get; set; }

        public DateTime CreatedDate { get; set; }

        public int UpdatedByUId { get; set; }

        public string UpdatedByUName { get; set; }

        public DateTime UpdatedDate { get; set; }

    }
    public class STATE
    {
        public int? Stat_Id { get; set; }
        public string? Code { get; set; }
        public string? Name { get; set; }
        public int? Coun_Id { get; set; }
        public string? GstCode { get; set; }
        public string? IsActive { get; set; }
        public string? UpdatedByUName { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int CretedByUId { get; set; }
        public int UpdatedByUId { get; set; }
        public string? CretedByUName { get; set; }
    }
    public class EmployeeMaster
    {
        public int? EmpID { get; set; }
        public string? EmpCode { get; set; }
        public string? FristName { get; set; }
        public string? MiddleName { get; set; }
        public string? LastName { get; set; }
        public string? CompanyID { get; set; }
        public string? DeptID { get; set; }


        public string? HolidayID { get; set; }
        public string? EmploymentType { get; set; }

        public string? Date_of_Joining { get; set; }
        public string? Date_of_Confirmation { get; set; }

        public string? Date_of_Resigning { get; set; }
        public string? Status { get; set; }
        public string? Aadhar_No { get; set; }
        public string? Gender { get; set; }


        public string? Location { get; set; }
        public string? ShiftGroup { get; set; }
        public string? IsActive { get; set; }

        public int? CreatedByUId { get; set; }

        public string? CreatedByUName { get; set; }
        public DateTime CreatedDate { get; set; }

        public int? UpdatedByUId { get; set; }
        public string? UpdatedByUName { get; set; }
        public DateTime UpdatedDate { get; set; }


    }
    public class CompanyWithAttachmentsPayload
    {
        public CompanyMaster FormData { get; set; }
        public List<Attachment> Attachments { get; set; }
    }
    public class Attachment
    {
        public int? AttachmentID { get; set; }
        public int? UserID { get; set; }
        public int? CompanyID { get; set; }
        public string? OBJType { get; set; }
        public string? Image { get; set; }
        public string CreatedByUId { get; set; }
        public string CreatedByUName { get; set; }
        public DateTime CreatedDate { get; set; }
        public string UpdatedByUId { get; set; }
        public string UpdatedByUName { get; set; }
        public DateTime UpdatedDate { get; set; }
    }
    public class CompanyMaster
    {
        public string? CompanyID { get; set; }
        public string? CompanyCode { get; set; }
        public string? CompanyName { get; set; }
        public string? Longitude { get; set; }
        public string? Latitude { get; set; }
        public string? Location { get; set; }
        public string? GeoFenceRadius { get; set; }

        public string? Address1 { get; set; }
        public string? Address2 { get; set; }
        public string? City { get; set; }

        public string? Stat_Id { get; set; }
        public string? Coun_Id { get; set; }

        public string? Pincode { get; set; }
        public string? PhoneNo { get; set; }
        public string? Email { get; set; }
        public string? Website { get; set; }

        public string? GSTNo { get; set; }
        public string? PANNo { get; set; }
        public string? PFNo { get; set; }
        public string? ESINo { get; set; }

        public string? Logo { get; set; }

        public string? OfficeStartTime { get; set; }
        public string? OfficeEndTime { get; set; }

        public string? GraceMinutes { get; set; }
        public string? HalfDayHours { get; set; }
        public string? FullDayHours { get; set; }

        public string? SalaryCycleDay { get; set; }

        public int PFApplicable { get; set; }
        public string? PFPercent { get; set; }

        public int ESIApplicable { get; set; }
        public string? ESIPercent { get; set; }

        public int AllowHalfDay { get; set; }
        public string? PaidLeavesPerYear { get; set; }

        public int GeoFenceRequired { get; set; }
        public int PhotoRequired { get; set; }

        public string? WeekOffDay { get; set; }
        public string? TimeZone { get; set; }

        public int IsActive { get; set; }
        public int CreatedByUId { get; set; }
        public DateTime? CreatedOn { get; set; }
    }
    public class ShiftMaster
    {
        public int? ShiftID { get; set; }
        public string? CompanyID { get; set; }
        public int? BranchID { get; set; }
        public string ShiftName { get; set; }
        public string ShortName { get; set; }

        public TimeSpan? StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }

        public TimeSpan? Break1StartTime { get; set; }
        public TimeSpan? Break1EndTime { get; set; }

        public TimeSpan? Break2StartTime { get; set; }
        public TimeSpan? Break2EndTime { get; set; }

        public int PunchBeginBefore_Min { get; set; }
        public int PunchEndAfter_Min { get; set; }

        public int GraceTime_Min { get; set; }

        public int IsPartialDayAllowed { get; set; }
        public TimeSpan? PartialBeginAt { get; set; }
        public TimeSpan? PartialEndAt { get; set; }

        public int IsActive { get; set; }

         public int CreatedByUId { get; set; }
        public string CreatedByUName { get; set; }
        public DateTime CreatedDate { get; set; }

        public int UpdatedByUId { get; set; }
        public string UpdatedByUName { get; set; }
        public DateTime UpdatedDate { get; set; }
    }
    public class LeaveMaster
    {
        public int LeaveID { get; set; }
        public int? CompanyID { get; set; }
        public int? BranchID { get; set; }
        public string LeaveName { get; set; }
        public string ShortName { get; set; }
        public decimal YearlyLimit { get; set; }
        public decimal CarryForwardLimit { get; set; }
        public string ApplicableTo { get; set; }
        public string Description { get; set; }
        public string IsActive { get; set; }
        public int CreatedByUId { get; set; }
        public string CreatedByUName { get; set; }
        public DateTime CreatedDate { get; set; }
        public int UpdatedByUId { get; set; }
        public string UpdatedByUName { get; set; }
        public DateTime? UpdatedDate { get; set; }
    }
    public class SaleryNotification
    {
        public int ID { get; set; }
        public int UserID { get; set; }
        public int CompanyID { get; set; }
        public string Username { get; set; }
        public string Months { get; set; }
        public string Year { get; set; }
        public string MonthlyPayAmt { get; set; }
        public string PerDaySalary { get; set; }
        public string PerHourSalary { get; set; }
        public string TotalHrs { get; set; }
        public string LateMark { get; set; }
        public string LateMPenalty { get; set; }
        public string NetPayable { get; set; }
        public string Status { get; set; }
        public string Remark { get; set; }
        public int CreatedByUId { get; set; }
        public string CreatedByUName { get; set; }
        public DateTime CreatedDate { get; set; }
        public int UpdatedByUId { get; set; }
        public string UpdatedByUName { get; set; }
        public DateTime? UpdatedDate { get; set; }
    }
    public class EmployeePayroll
    {
        public int EmployeePayrollId { get; set; }
        public int? PayrollId { get; set; }
        public int? UserID { get; set; }
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public int? DepartmentID { get; set; }
        public string Designation { get; set; }
        public DateTime? DOJ { get; set; }
        public decimal? PresentDays { get; set; }
        public decimal? AbsentDays { get; set; }
        public decimal? LeaveDays { get; set; }
        public int? Holidays { get; set; }
        public int? WeekOffs { get; set; }
        public int? TotalWorkingDays { get; set; }
        public decimal? OTHours { get; set; }
        public decimal? Basic { get; set; }
        public decimal? HRA { get; set; }
        public decimal? Conveyance { get; set; }
        public decimal? MedicalAllowance { get; set; }
        public decimal? SpecialAllowance { get; set; }
        public decimal? Bonus { get; set; }
        public decimal? Incentive { get; set; }
        public decimal? Arrears { get; set; }
        public decimal? OvertimeWages { get; set; }
        public decimal? GrossEarnings { get; set; }
        public decimal? PFEmployee { get; set; }
        public decimal? PFEmployer { get; set; }
        public decimal? ESIEmployee { get; set; }
        public decimal? ESIEmployer { get; set; }
        public decimal? ProfessionalTax { get; set; }
        public decimal? TDS { get; set; }
        public decimal? LoanDeduction { get; set; }
        public decimal? AdvanceDeduction { get; set; }
        public decimal? OtherDeductions { get; set; }
        public decimal? TotalDeductions { get; set; }
        public decimal? NetPay { get; set; }
        public string NetPayInWords { get; set; }
        public string BankName { get; set; }
        public string BankAccountNo { get; set; }
        public string IFSCCode { get; set; }
        public string PANNo { get; set; }
        public string UANNo { get; set; }
        public string ESINo { get; set; }
        public DateTime? PaymentDate { get; set; }
        public string PaymentReference { get; set; }
        public string Remarks { get; set; }
        public bool? IsVerified { get; set; }
        public int? VerifiedBy { get; set; }
        public DateTime? VerifiedDate { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string EmployeeStatus { get; set; }
    }
    public class HolidayMasterModel
    {
        public int HolidayID { get; set; }
        public string HolidayName { get; set; }
        public string HolidayType { get; set; }
        public int CompanyID { get; set; }
        public int? BranchID { get; set; }
        public DateTime HolidayDate { get; set; }
        public string Description { get; set; }
        public string IsActive { get; set; }

        public int CreatedByUId { get; set; }

        public string CreatedByUName { get; set; }

        public DateTime CreatedDate { get; set; }

        public int? UpdatedByUId { get; set; }

        public string UpdatedByUName { get; set; }

        public DateTime? UpdatedDate { get; set; }
    }
    public class Attendance
    {
        public int Id { get; set; }
        public int CompanyID { get; set; }
        public string UserID { get; set; }
        public string UserName { get; set; }
        public string Type { get; set; } // IN or OUT
        public string PhotoBase64 { get; set; }
        public string Location { get; set; }
        public string Coordinates { get; set; }
        public int Confidence { get; set; }
        public bool IsAuto { get; set; } // New: Whether captured automatically
        public DateTime AttendanceDate { get; set; }
        public string Time { get; set; }
        public DateTime CreatedAt { get; set; }
    }
    public class DailyAttendance
    {
        public int Id { get; set; }
        public int CompanyID { get; set; }
        public string UserID { get; set; }
        public string UserName { get; set; }
        public DateTime AttendanceDate { get; set; }
        public string InTime { get; set; }
        public string OutTime { get; set; }
        public string InPhoto { get; set; }
        public string OutPhoto { get; set; }
        public string InLocation { get; set; }
        public string OutLocation { get; set; }
        public DateTime CreatedAt { get; set; }
    }
    public class DepartmentShiftModel
    {
        public string DepartmentShiftID { get; set; }
        public string CompanyID { get; set; }
        public string DepartmentID { get; set; }
        public string ShiftID { get; set; }

        public string CompanyName { get; set; }
        public string DepartmentName { get; set; }
        public string ShiftName { get; set; }

        public DateTime? From_Date { get; set; }
        public DateTime? To_Date { get; set; }

        public string IsActive { get; set; }

         public DateTime? CreatedDate { get; set; }
        public string CreatedByUId { get; set; }
        public string CreatedByUName { get; set; }

        public DateTime? UpdatedDate { get; set; }
        public string UpdatedByUId { get; set; }
        public string UpdatedByUName { get; set; }
    }
    public class Department
    {
        public string DepartmentID { get; set; }
        public int? BranchID { get; set; }
        public string DepartmentName { get; set; }
        public string ShortName { get; set; }
        public string CompanyID { get; set; }
        public string Description { get; set; }
        public string IsActive { get; set; }

        public string CreatedByUId { get; set; }
        public string CreatedByUName { get; set; }
        public DateTime CreatedDate { get; set; }

        public string UpdatedByUId { get; set; }
        public string UpdatedByUName { get; set; }
        public DateTime UpdatedDate { get; set; }
    }
    public class DepartmentShift
    {
        public string DepartmentShiftID { get; set; }

        public string DeptShiftName { get; set; }   

        public string CompanyID { get; set; }
        public string DepartmentID { get; set; }
        public string ShiftID { get; set; }             

        public DateTime? From_Date { get; set; }      
        public DateTime? To_Date { get; set; }       

        public string IsActive { get; set; }           

        public string CreatedByUId { get; set; }
        public string CreatedByUName { get; set; }
        public DateTime CreatedDate { get; set; }

        public string UpdatedByUId { get; set; }
        public string UpdatedByUName { get; set; }
        public DateTime UpdatedDate { get; set; }
    }
    public class ShiftGroupModel
    {
        public string ShiftGroupID { get; set; }  
        public string ShiftID { get; set; } 
        public string ShiftGroupName { get; set; }  
        public string ShortName { get; set; }  
        public string IsActive { get; set; }
        public string? UpdatedByUName { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string CreatedByUId { get; set; }
        public string UpdatedByUId { get; set; }
        public string? CreatedByUName { get; set; }
    }
    public class CategoryMaster
    {
        public int? CategoryID { get; set; }
        public int? CompanyID { get; set; }
        public int? BranchID { get; set; }
        public int? UserID { get; set; }
        public string? CategoryName { get; set; }
        public string? ShortName { get; set; }
        public string? MinOT { get; set; }
        public string? MaxOT { get; set; }
        public string? GraceTime_LateComing { get; set; }

        public string? Gracetime_EarlyGoing { get; set; }
        public string? WeeklyOff { get; set; }
        public string? HalfDay_MinWorkMinutes { get; set; }

        public string? Absent_MinWorkMinutes { get; set; }
        public string? PD_Half_Min { get; set; }

        public string? PD_Absent_Min { get; set; }
        public string? Mark { get; set; }
        public string? AB_Late_Days { get; set; }
        public string? HD_LateBy_Min { get; set; }

        public string? HD_EarlyBy_Min { get; set; }
        public string? IsActive { get; set; }
        public string? GeoFenceRequired { get; set; }

        public string? UpdatedByUName { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int CreatedByUId { get; set; }
        public int UpdatedByUId { get; set; }
        public string? CreatedByUName { get; set; }
    }
    public class ShiftRosterModel
    {
        public string? ID { get; set; }
        public int? CompanyID { get; set; }
        public int? BranchID { get; set; }
        public string? UserID { get; set; }
        public string? ShiftID { get; set; }
        public string? OutTime { get; set; }
        public string? InTime { get; set; }
        public string? RosterDate { get; set; }
        public string? DayType { get; set; }
        public string? WeekNumber { get; set; }
        public string? RosterMonth { get; set; }
        public string? RosterYear { get; set; }
        public string? IsChanged { get; set; }
        public string? ChangedBy { get; set; }
        public string? ChangeReason { get; set; }
        public string? IsActive { get; set; }
        public string? UpdatedByUName { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int CreatedByUId { get; set; }
        public int UpdatedByUId { get; set; }
        public string? CreatedByUName { get; set; }

    }
    public class BankMasterModel
    {
        public int? BankId { get; set; }
        public int? CompanyID { get; set; }
        public int? BranchID { get; set; }
        public string? UserID { get; set; }
        public string? BankName { get; set; }
        public string? BranchName { get; set; }
        public string? Location { get; set; }
        public string? AccountNumber { get; set; }
        public string? IFSCNumber { get; set; }
        public string? IsActive { get; set; }
        public string? UpdatedByUName { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int CreatedByUId { get; set; }
        public int UpdatedByUId { get; set; }
        public string? CreatedByUName { get; set; }

    }
    public class ESkillPerformance
    {
        public int SkillPID { get; set; }
        public int CompanyID { get; set; }
        public int? BranchID { get; set; }
        public int UserID { get; set; }
        public string SkillName { get; set; }
        public string SkillCategoryName { get; set; }
        public string SkillLevelName { get; set; }
        public DateTime? AssessmentDate { get; set; }
        public int AssessedByUserID { get; set; }
        public bool? IsApproved { get; set; }
        public string? IsActive { get; set; }
        public decimal? PerformanceScore { get; set; }
        public decimal? ProjectCompletionRate { get; set; }
        public decimal? QualityRating { get; set; }
        public decimal? ProductivityScore { get; set; }
        public decimal? EfficiencyRating { get; set; }
        public decimal? TimelinessScore { get; set; }
        public string ReviewPeriod { get; set; }
        public int? ReviewYear { get; set; }
        public decimal? SkillProficiencyYears { get; set; }
        public string Certifications { get; set; }
        public string ProjectsWorked { get; set; }
        public string ManagerRemarks { get; set; }
        public string SelfRemarks { get; set; }
        public string ImprovementAreas { get; set; }
        public int CreatedByUId { get; set; }
        public string CreatedByUName { get; set; }
        public DateTime CreatedDate { get; set; }
        public int? UpdatedByUId { get; set; }
        public string UpdatedByUName { get; set; }
        public DateTime? UpdatedDate { get; set; }
    }
    public class Master_Asset
    {
        public int AssetID { get; set; }
        public int? CompanyID { get; set; }
        public int? BranchID { get; set; }
        public string AssetCode { get; set; }
        public string AssetType { get; set; }
        public string AssetCategory { get; set; }
        public string AssetName { get; set; }
        public string AssetModel { get; set; }
        public string Brand { get; set; }
        public string SerialNumber { get; set; }
        public string AssetTag { get; set; }
        public string PurchaseDate { get; set; }
        public decimal? PurchaseValue { get; set; }
        public string VendorName { get; set; }
        public string InvoiceNumber { get; set; }
        public string WarrantyExpiryDate { get; set; }
        public string WarrantyDetails { get; set; }
        public string ReturnDate { get; set; }
        public string ReturnRemark { get; set; }
        public string CurrentStatus { get; set; }
        public string CurrentLocation { get; set; }
        public string Condition { get; set; }
        // 🔥 FIX: Change from string to bool
        public bool IsActive { get; set; }
        public string Specifications { get; set; }
        public string Accessories { get; set; }
        public string InsuranceDetails { get; set; }
        public decimal? DepreciationRate { get; set; }

        // Audit fields
        public int CreatedByUId { get; set; }
        public string CreatedByUName { get; set; }
        public DateTime CreatedDate { get; set; }
        public int? UpdatedByUId { get; set; }
        public string UpdatedByUName { get; set; }
        public DateTime? UpdatedDate { get; set; }
    }
    public class FinancialYear
    {
        public string? FYID { get; set; }
        public int? CompanyID { get; set; }
        public int? BranchID { get; set; }
        public string? FYCode { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? Year { get; set; }
        public string? PeriodType { get; set; }
        public string? Status { get; set; }
        public string? CretedByUId { get; set; }
        public string? CretedByUName { get; set; }

        public DateTime? CreatedDate { get; set; }
        public string? UpdatedByUId { get; set; }
        public string? UpdatedByUName { get; set; }
        public DateTime? UpdatedDate { get; set; }
    }
    public class BranchMaster
    {
        public string? BranchID { get; set; }
        public int? CompanyID { get; set; }
        public string? BranchName { get; set; }
        public string? BranchCode { get; set; }
        public string? Description { get; set; }
        public string? IsActive { get; set; }
        public string? GeoFenceRequired { get; set; }
        public string? GeoFenceRadius { get; set; }
        public string? Latitude { get; set; }
        public string? Longitude { get; set; }
        public string? UpdatedByUName { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int CreatedByUId { get; set; }
        public int UpdatedByUId { get; set; }
        public string? CreatedByUName { get; set; }

    }
    public class BulkMasterDataPayload
    {
        public List<DepartmentPayload> departments { get; set; }
        public List<UserPayload> users { get; set; }
        public List<LinkedUserPayload> linkedUserIds { get; set; }
        public List<BankMasterPayload> bankMaster { get; set; }
    }
    public class DepartmentPayload
    {
        public int CompanyID { get; set; }
        public string DepartmentName { get; set; }
        public string ShortName { get; set; }
        public string Description { get; set; }
        public string IsActive { get; set; }
    }
    public class UserPayload
    {
        public int CompanyID { get; set; }
        public string UserCode { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string Role { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public DateTime? DOJ { get; set; }
        public DateTime? DOB { get; set; }
        public string Department { get; set; }
        public string MobileNo { get; set; }
        public string AdharNo { get; set; }
        public string PanNo { get; set; }
        public string UANNo { get; set; }
        public string Designation { get; set; }
        public string InTime { get; set; }
        public string OutTime { get; set; }
        public string Gender { get; set; }
        public string BloodGroup { get; set; }
        public string Location { get; set; }
        public string Status { get; set; }
        public string EmploymentType { get; set; }
        public int? WorkHrs { get; set; }
        public decimal? MonthlyPayAmt { get; set; }
        public int IsActive { get; set; }

        // NEW FIELDS - Add these:
        public string EPayrollType { get; set; }
        public string IsPerDay { get; set; }
        public string LinkedUserCode { get; set; }
    }
    public class LinkedUserPayload
    {
        public int CompanyID { get; set; }
        public string EmployeeCode { get; set; }
        public string ManagerCode { get; set; }
    }
    public class BankMasterPayload
    {
        public int CompanyID { get; set; }
        public int? BranchID { get; set; }
        public string UserCode { get; set; }
        public string UserName { get; set; }
        public string BankName { get; set; }
        public string BranchName { get; set; }
        public string Location { get; set; }
        public string AccountNumber { get; set; }
        public string IFSCNumber { get; set; }
        public string ESINumber { get; set; }
        public string IsActive { get; set; }
    }
    public class BulkAttendanceRequest
    {
        public List<AttendanceRecord> attendanceData { get; set; }
    }
    public class AttendanceRecord
    {
        public string postingDate { get; set; }  // camelCase
        public string inTime { get; set; }       // camelCase
        public string outTime { get; set; }      // camelCase
        public int userID { get; set; }          // camelCase
        public string userName { get; set; }     // camelCase
        public int companyID { get; set; }
        public int CreatedByUId { get; set; }
    }
    public class CandidateData
    {
        public string? CandidateID { get; set; }
        public string? CompanyID { get; set; }
        public string? DepartmentID { get; set; }
        public string? FullName { get; set; }
        public string? Designation { get; set; }
        public string? Email { get; set; }
        public string? MobileNo { get; set; }
        public string? Gender { get; set; }
        public string? Location { get; set; }
        public string? Status { get; set; }

        public int CreatedByUId { get; set; }
        public DateTime? CreatedDate { get; set; }

    }
    // Model for email request
    public class EmailRequestModel
    {
        public string CandidateEmail { get; set; }
        public string CandidateName { get; set; }
        public string CompanyEmail { get; set; }
        public string CompanyName { get; set; }
        public string PdfBase64 { get; set; } // Base64 encoded PDF
        public string DocumentType { get; set; } // "OfferLetter" or "AppointmentLetter"
    }
    public class CandidateSalaryModel
    {
        public int CSalaryId { get; set; }
        public int CandidateID { get; set; }
        public int CompanyID { get; set; }
        public DateTime? EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public bool IsActive { get; set; }
        public decimal GrossSalary { get; set; }
        public decimal MonthlySalary { get; set; }
        public decimal TotalDeduction { get; set; }
        public decimal TotalCTC { get; set; }
        public int? CreatedByUId { get; set; }
        public string? CreatedByUName { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int? UpdatedByUId { get; set; }
        public string? UpdatedByUName { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public List<CandidateSalaryComponentModel> SalaryComponents { get; set; }
    }
    public class CandidateSalaryComponentModel
    {
        public int PESCId { get; set; }
        public int SalaryComponentId { get; set; }
        public decimal ComValueYearly { get; set; }
        public decimal ComValueMonthly { get; set; }
        public int CSalaryId { get; set; }
        public decimal GrossSalary { get; set; }
    }
}











