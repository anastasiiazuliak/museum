namespace Museum.Data.Exceptions;

public sealed class HallValidationException(string message) : Exception(message);
