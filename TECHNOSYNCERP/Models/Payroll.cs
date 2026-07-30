
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TECHNOSYNCERP.Models
{
    public class EmployeeSalaryModel
    {
        public int SalaryId { get; set; }
        public int UserID { get; set; }
        public int CompanyID { get; set; }
        public DateTime? EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public bool IsActive { get; set; }
        public decimal GrossSalary { get; set; }
        public decimal MonthlySalary { get; set; }
        public decimal TotalDeduction { get; set; }
        public decimal TotalCTC { get; set; }
        public List<EmployeeSalaryComponentModel> SalaryComponents { get; set; }
    }

    public class EmployeeSalaryComponentModel
    {
        public int PESCId { get; set; }
        public int SalaryComponentId { get; set; }
        public decimal ComValueYearly { get; set; }
        public decimal ComValueMonthly { get; set; }
        public int SalaryId { get; set; }
        public decimal GrossSalary { get; set; }
    }
    public class EmployeeSalaryDetail
    {
        public int UserID { get; set; }
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public int DepartmentID { get; set; }
        public string DepartmentName { get; set; }
        public string Designation { get; set; }
        public DateTime? DOJ { get; set; }
        public string PANNo { get; set; }
        public string UANNo { get; set; }
        public string ESINo { get; set; }
        public string BankName { get; set; }
        public string BankAccountNo { get; set; }
        public string IFSCCode { get; set; }
        public int SalaryId { get; set; }
        public decimal GrossSalary { get; set; }
        public DateTime? EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public List<SalaryComponentDetail> SalaryComponents { get; set; }
    }

    public class SalaryComponentDetail
    {
        public int SalaryComponentId { get; set; }
        public string ComponentName { get; set; }
        public string ComponentCode { get; set; }
        public string ComponentType { get; set; }
        public string CalculationType { get; set; }
        public bool IsPartOfGross { get; set; }
        public bool IsTaxable { get; set; }
        public bool IsFixed { get; set; }
        public decimal ComValueYearly { get; set; }
        public decimal ComValueMonthly { get; set; }
    }
    public class EmployeePayrollDetail
    {
        public int UserID { get; set; }
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public int DepartmentID { get; set; }
        public string DepartmentName { get; set; }
        public string Designation { get; set; }
        public DateTime? DOJ { get; set; }
        public string PANNo { get; set; }
        public string UANNo { get; set; }
        public string ESINo { get; set; }
        public string BankName { get; set; }
        public string BankAccountNo { get; set; }
        public string IFSCCode { get; set; }

        public decimal PresentDays { get; set; }
        public int AbsentDays { get; set; }
        public int LeaveDays { get; set; }
        public int Holidays { get; set; }
        public int WeekOffs { get; set; }
        public int TotalWorkingDays { get; set; }
        public int LateMarks { get; set; }
        public int HalfDays { get; set; }
        public decimal OTHours { get; set; }

        public decimal Basic { get; set; }
        public decimal HRA { get; set; }
        public decimal Conveyance { get; set; }
        public decimal MedicalAllowance { get; set; }
        public decimal SpecialAllowance { get; set; }
        public decimal Bonus { get; set; }
        public decimal Incentive { get; set; }
        public decimal Arrears { get; set; }
        public decimal OvertimeWages { get; set; }
        public decimal GrossEarnings { get; set; }

        public decimal PFEmployee { get; set; }
        public decimal PFEmployer { get; set; }
        public decimal ESIEmployee { get; set; }
        public decimal ESIEmployer { get; set; }
        public decimal ProfessionalTax { get; set; }
        public decimal TDS { get; set; }
        public decimal LoanDeduction { get; set; }
        public decimal AdvanceDeduction { get; set; }
        public decimal OtherDeductions { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetPay { get; set; }

        public string SalaryComponents { get; set; }
        public string DeductionComponents { get; set; }
    }
    public class ProcessPayrollRequest
    {
        public int CompanyId { get; set; }
        public int Month { get; set; }
        public int Year { get; set; }
    }
    public class LoanAdvances
    {
        public int? LoanId { get; set; }
        public int? UserID { get; set; }
        public int? CompanyID { get; set; }
        public string? LoanType { get; set; }
        public string? DeductionType { get; set; }
        public DateTime? RequestDate { get; set; }
        public decimal? Amount { get; set; }
        public string? Purpose { get; set; }
        public string? NoOfInstallments { get; set; }
        public string? InstallmentAmount { get; set; }
        public string? StartMonth { get; set; }
        public string? StartYear { get; set; }
        public string? ApprovedAmount { get; set; }
        public string? BalanceAmount { get; set; }
        public string? Remarks { get; set; }
        public int? ApprovedBy { get; set; }
        public DateTime? ApprovedDate { get; set; }
        public string? Status { get; set; }
        public int? CreatedByUId { get; set; }
        public string? CreatedByUName { get; set; }
        public DateTime? CreatedDate { get; set; }
    }
    public class cancleLoanAdvances
    {
        public int? LoanId { get; set; }
        public int? UserID { get; set; }
        public string? Remarks { get; set; }
        public string? Status { get; set; }
      
    }
}