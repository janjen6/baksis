namespace Baksis.Application;

/// <summary>One page of a longer list. TotalCount lets the client show how many pages there are.</summary>
public sealed record Page<T>(IReadOnlyList<T> Items, int TotalCount);
