namespace ArsPrimera.Autorizaciones.Application.Comun.Excepciones;

public sealed class NoEncontradoException(string message) : Exception(message);

/// <summary>La operación choca con el estado actual del recurso (por ejemplo, autorización inactiva).</summary>
public sealed class ConflictoException(string message) : Exception(message);

/// <summary>El recurso fue modificado por otro usuario después de ser consultado.</summary>
public sealed class ConcurrenciaException(string message) : Exception(message);

/// <summary>Se reutilizó una clave de idempotencia con un contenido distinto al original.</summary>
public sealed class IdempotenciaException(string message) : Exception(message);
