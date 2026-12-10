namespace Museum.Data.Exceptions;

public sealed class ExhibitValidationException(string message) : Exception(message);
