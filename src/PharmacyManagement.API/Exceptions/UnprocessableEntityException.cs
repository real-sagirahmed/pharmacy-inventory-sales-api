namespace PharmacyManagement.API.Exceptions;

public sealed class UnprocessableEntityException(string message)
    : ApiException(StatusCodes.Status422UnprocessableEntity, "Unprocessable Entity", message);
