namespace Authoring.Dvd;

/// <summary>The 8-byte instructions of the DVD player's virtual machine.</summary>
public static class VmCommands
{
    public static byte[] Exit() => [0x30, 0x01, 0, 0, 0, 0, 0, 0];

    /// <summary>Play title n of the disc. Allowed from first-play and the disc menu domain.</summary>
    public static byte[] JumpTitle(int title) => [0x30, 0x02, 0, 0, 0, (byte)title, 0, 0];

    /// <summary>From inside a title, run a program chain of the disc menu domain.</summary>
    public static byte[] CallVmgmPgc(int pgc) => [0x30, 0x08, (byte)(pgc >> 8), (byte)pgc, 0, 0xC0, 0, 0];

    /// <summary>From first-play or a title set menu, run a program chain of the disc menu domain.</summary>
    public static byte[] JumpVmgmPgc(int pgc) => [0x30, 0x06, (byte)(pgc >> 8), (byte)pgc, 0, 0xC0, 0, 0];

    /// <summary>Continue with another program chain in the same domain.</summary>
    public static byte[] LinkPgc(int pgc) => [0x20, 0x04, 0, 0, 0, 0, (byte)(pgc >> 8), (byte)pgc];

    /// <summary>From a menu, return to where playback was.</summary>
    public static byte[] Resume() => [0x20, 0x01, 0, 0, 0, 0, 0, 0x10];

    /// <summary>Choose audio and/or subtitle streams. Subtitle -1 turns them off.</summary>
    public static byte[] SetStreams(int? audio, int? subtitle) =>
    [
        0x51, 0, 0,
        (byte)(audio is { } a ? 0x80 | a : 0),
        // Bit 7 says "set it"; bit 6 says "show it"; stream 62 means none.
        (byte)(subtitle is { } s ? s < 0 ? 0x80 | 62 : 0xC0 | s : 0),
        0, 0, 0,
    ];

    /// <summary>Which button will be highlighted when the next menu appears (1-based).</summary>
    public static byte[] SetHighlight(int button) => [0x56, 0, 0, 0, (byte)(button << 2), 0, 0, 0];

    /// <summary>Jump to program (chapter) n of the current program chain.</summary>
    public static byte[] LinkProgram(int program) => [0x20, 0x06, 0, 0, 0, 0, 0, (byte)program];

    /// <summary>Set general register g to a value.</summary>
    public static byte[] Set(int register, int value) =>
        [0x71, 0, 0, (byte)register, (byte)(value >> 8), (byte)value, 0, 0];

    /// <summary>Copy one general register to another.</summary>
    public static byte[] Copy(int to, int from) => [0x61, 0, 0, (byte)to, 0, (byte)from, 0, 0];

    /// <summary>If general register g equals value, continue with another program chain.</summary>
    public static byte[] LinkPgcIfEqual(int register, int value, int pgc) =>
        [0x20, 0xA4, 0, (byte)register, (byte)(value >> 8), (byte)value, (byte)(pgc >> 8), (byte)pgc];

    /// <summary>If general register g equals value, jump to a program.</summary>
    public static byte[] LinkProgramIfEqual(int register, int value, int program) =>
        [0x20, 0xA6, 0, (byte)register, (byte)(value >> 8), (byte)value, 0, (byte)program];
}
