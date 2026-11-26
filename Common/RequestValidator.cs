namespace TeachBack.Common;

/// <summary>Runs DataAnnotations validation and converts failures into the standard error format.</summary>
public static class RequestValidator
{
    public static void Validate<T>(T request) where T : notnull
    {
        var results = new List<ValidationResult>();
        if (!Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true))
        {
            throw AppErrors.Validation(string.Join(" ", results.Select(r => r.ErrorMessage)));
        }
    }
}