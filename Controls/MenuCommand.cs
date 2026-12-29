namespace Nibble;

/// <summary>
/// One line in the command menu.
/// </summary>
public record MenuCommand(string Title, string Shortcut, Action Run);
