namespace POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.NativeProcessing.Models;

public class AS4ValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public string? ProfileName { get; set; }
    
    public static AS4ValidationResult Success() => new() { IsValid = true };
    public static AS4ValidationResult Success(string profileName) => new() { IsValid = true, ProfileName = profileName };
    public void AddError(string error) => Errors.Add(error);
    public void AddWarning(string warning) => Warnings.Add(warning);
}
