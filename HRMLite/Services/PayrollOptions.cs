namespace HRMLite.Services;

public class PayrollOptions
{
    public int StandardWorkDays { get; set; } = 22;
    public decimal OvertimeMultiplier { get; set; } = 1.5m;
    public decimal BhxhRate { get; set; }
    public decimal BhytRate { get; set; }
    public decimal BhtnRate { get; set; } = 0.01m;
    public decimal PersonalIncomeTaxRate { get; set; }
    public decimal LateEarlyDeductionPerMinute { get; set; }
}
