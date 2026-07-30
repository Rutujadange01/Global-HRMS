namespace TECHNOSYNCERP.Models
{
    public class Loan
    {
    }
    public class LoanRequest
    {
        public int LoanId { get; set; }
        public int? UserID { get; set; }
        public int? CompanyID { get; set; }
        public string? LoanType { get; set; }
        public string? DeductionType { get; set; }
        public DateTime? RequestDate { get; set; }
        public decimal? Amount { get; set; }
        public string? Purpose { get; set; }

        public int? NoOfInstallments { get; set; }
        public decimal? InstallmentAmount { get; set; }

        public string? StartMonth { get; set; }
        public string? StartYear { get; set; }

        public decimal? ApprovedAmount { get; set; }
        public decimal? HRApprovedAmount { get; set; }
        public decimal? BalanceAmount { get; set; }

        public string? Remarks { get; set; }

        public int? ApprovedBy { get; set; }
        public DateTime? ApprovedDate { get; set; }
        public DateTime? Rejecteddate { get; set; }

        public string? Status { get; set; }

        public int? CreatedByUId { get; set; }
        public string? CreatedByUName { get; set; }
        public DateTime? CreatedDate { get; set; }
    }
    public class cancleLoanRequest
    {
        public int? LoanId { get; set; }
        public int? UserID { get; set; }
        public string? Remarks { get; set; }
        public string? Status { get; set; }

    }
    public class ClosureCertificate
    {
        public int ClosureID { get; set; }
        public int LoanId { get; set; }
        public string? ApplicationID { get; set; }
        public string? EmployeeID { get; set; }
        public int? EmployeeUID { get; set; }
        public decimal? PrincipalAmount { get; set; }
        public decimal? TotalInterestPaid { get; set; }
        public decimal? TotalPenaltyPaid { get; set; }
        public decimal? TotalPaidAmount { get; set; }
        public DateTime? ClosureDate { get; set; }
        public DateTime? CertificateIssueDate { get; set; }
        public string? CertificateNumber { get; set; }
        public string? NOCDocumentPath { get; set; }
        public string? ClosureStatus { get; set; }
        public string? ClosureType { get; set; }
        public string? Remarks { get; set; }
        public int? ClosedByUID { get; set; }
        public string? ClosedByName { get; set; }
        public DateTime? CreatedDate { get; set; }
    }
    public class LoanApprovalFlow
    {
        public int ApprovalFlowID { get; set; }
        public int LoanId { get; set; }
        public int? UserID { get; set; }
        public int? ApprovalLevel { get; set; }

        public int? ApproverUID { get; set; }
        public string? ApproverName { get; set; }
        public string? ApprovalStatus { get; set; }
        public decimal? ApprovedAmount { get; set; }
        public DateTime? ApprovalDate { get; set; }
        public string? Comments { get; set; }
        public DateTime? CreatedDate { get; set; }
        public DateTime? Rejecteddate { get; set; }
    }

    public class LoanDisbursement
    {
        public int DisbursementID { get; set; }
        public int LoanId { get; set; }
        public int ApprovalID { get; set; }
        public decimal? SanctionedAmount { get; set; }
        public decimal? DisbursedAmount { get; set; }
        public DateTime? DisbursementDate { get; set; }
        public string? ModeOfPayment { get; set; }
        public string? BankName { get; set; }
        public string? AccountNumber { get; set; }
        public string? Emp_BankName { get; set; }
        public string? Emp_AccountNumber { get; set; }
        public string? TransactionRef { get; set; }
        public int? DisbursedByUID { get; set; }
        public string? DisbursedByName { get; set; }
        public string? DisbursementStatus { get; set; }
        public string? Remarks { get; set; }
        public DateTime? CreatedDate { get; set; }
    }
    public class LoanEMIDeduction
    {
        public int DeductionID { get; set; }
        public int LoanId { get; set; }
        public int? ApplicationID { get; set; }
        public int? EmployeeID { get; set; }
        public int? EmployeeUID { get; set; }
        public int? ScheduleID { get; set; }
        public int? InstallmentNo { get; set; }
        public decimal? EMIAmount { get; set; }
        public decimal? PrincipalAmount { get; set; }
        public decimal? InterestAmount { get; set; }
        public int? DeductionMonth { get; set; }
        public int? DeductionYear { get; set; }
        public DateTime? DueDate { get; set; }
        public DateTime? DeductionDate { get; set; }
        public string? DeductionStatus { get; set; }
        public string? TransactionReference { get; set; }
        public decimal? PenaltyAmount { get; set; }
        public string? PaymentMethod { get; set; }
        public string? Remarks { get; set; }
        public DateTime? CreatedDate { get; set; }
    }
    public class LoanEMISchedule
    {
        public int ScheduleID { get; set; }
        public int LoanId { get; set; }
        public int? InstallmentNo { get; set; }
        public DateTime? DueDate { get; set; }
        public decimal? EMIAmount { get; set; }
        public decimal? PrincipalAmount { get; set; }
        public decimal? InterestAmount { get; set; }
        public decimal? OutstandingBalance { get; set; }
        public string? Status { get; set; }
    }
    public class LoanHistoryLog
    {
        public int LogID { get; set; }
        public int? LoanId { get; set; }
        public string? Action { get; set; }
        public string? OldStatus { get; set; }
        public string? NewStatus { get; set; }
        public decimal? Amount { get; set; }
        public int? ActionByUID { get; set; }
        public string? ActionByName { get; set; }
        public DateTime? ActionDate { get; set; }
        public string? IPAddress { get; set; }
        public string? Remarks { get; set; }
    }
    public class LoanRepaymentTracking
    {
        public int RepaymentID { get; set; }
        public int LoanId { get; set; }
        public int? TotalEMIPaid { get; set; }
        public decimal? TotalPrincipalPaid { get; set; }
        public decimal? TotalInterestPaid { get; set; }
        public decimal? TotalPenaltyPaid { get; set; }
        public decimal? RemainingPrincipal { get; set; }
        public decimal? RemainingInterest { get; set; }
        public DateTime? LastPaymentDate { get; set; }
        public decimal? LastPaymentAmount { get; set; }
        public DateTime? NextDueDate { get; set; }
        public int? OverdueInstallments { get; set; }
        public decimal? OverdueAmount { get; set; }
        public DateTime? UpdatedDate { get; set; }
    }
    public class LoanStatusRequest
    {
        public int LoanId { get; set; }
        public string Status { get; set; }
    }

}
