namespace LibFuseSharp.Tests;

/// <summary>
/// Serializes tests that redirect <see cref="Console.Error"/> via <see cref="Console.SetError(TextWriter)"/>.
/// </summary>
[CollectionDefinition("Console", DisableParallelization = true)]
public sealed class ConsoleCollection;
