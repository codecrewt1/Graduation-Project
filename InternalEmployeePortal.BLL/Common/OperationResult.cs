namespace InternalEmployeePortal.BLL.Common;

public class OperationResult
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public string? SuccessMessage { get; init; }
    public int? ResultId { get; init; }

    public static OperationResult Ok(string? message = null, int? resultId = null) =>
        new() { Success = true, SuccessMessage = message, ResultId = resultId };

    public static OperationResult Fail(string error) => new() { Success = false, ErrorMessage = error };
}
