namespace AuctionHub.Application.Errors;

public static class AuctionErrors
{
    private const string GeneralField = "general";

    public static void ThrowIfError(AuctionError? error)
    {
        if (error is not null)
            throw ToException(error);
    }

    // Throws if the list (from Publish) is not empty.
    public static void ThrowIfErrors(IReadOnlyCollection<AuctionError> errors)
    {
        if (errors.Count == 0) return;

        // A non-validation error
        var nonValidation = errors.FirstOrDefault(e => e.Code != AuctionErrorCode.VALIDATION_ERROR);
        if (nonValidation is not null)
            throw ToException(nonValidation);

        // Collect all validation errors into one field -> message map.
        var fields = new Dictionary<string, string>();
        foreach (var e in errors)
        {
            var key = e.Field ?? GeneralField;
            fields[key] = fields.TryGetValue(key, out var existing)
                ? $"{existing} {e.Message}"
                : e.Message;
        }
        throw new AppValidationException(fields);
    }

    private static AppException ToException(AuctionError error) => error.Code switch
    {
        AuctionErrorCode.VALIDATION_ERROR =>
            new AppValidationException(new Dictionary<string, string> { [error.Field ?? GeneralField] = error.Message }),
        AuctionErrorCode.INVALID_STATE => new InvalidStateException(error.Message),
        AuctionErrorCode.FORBIDDEN => new ForbiddenException(error.Message),
        _ => new AppException(error.Code.ToString(), error.Message)
    };
}
