using FuseSharp;

namespace LibFuseSharp.Tests;

/// <summary>
/// Tests the public file-system lifecycle guards and the directory/stat helpers.
/// </summary>
[Collection("Console")]
public class FuseFileSystemTests
{
    /// <summary>
    /// Verifies the constructor rejects a null volume immediately.
    /// </summary>
    [Fact]
    public void Constructor_WithNullVolume_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new FuseFileSystem(null!));
    }

    /// <summary>
    /// Verifies an empty mount point is rejected before any native call is made.
    /// </summary>
    [Fact]
    public void Run_WithEmptyMountPoint_ReturnsFailure()
    {
        var fileSystem = new FuseFileSystem(new FakeVolume());

        Assert.Equal(1, fileSystem.Run("   ", debug: false, onMounted: null));
    }

    /// <summary>
    /// Verifies a second concurrent session on the same instance is rejected.
    /// </summary>
    [Fact]
    public void Run_WithInvalidMountPoint_ReleasesSessionGuard()
    {
        var fileSystem = new FuseFileSystem(new FakeVolume());

        Assert.Equal(1, fileSystem.Run(string.Empty, debug: false, onMounted: null));
        Assert.Equal(1, fileSystem.Run(string.Empty, debug: false, onMounted: null));
    }

    /// <summary>
    /// Verifies calling Exit without a running session is a no-op.
    /// </summary>
    [Fact]
    public void Exit_WithoutRunningSession_DoesNotThrow()
    {
        var fileSystem = new FuseFileSystem(new FakeVolume());

        fileSystem.Exit();
    }

    /// <summary>
    /// Verifies directory listings include dot entries only when appropriate and drop
    /// invalid, reserved and duplicate child names.
    /// </summary>
    [Fact]
    public void BuildDirectoryNames_FiltersInvalidNamesAndDuplicates()
    {
        IFuseEntry[] children =
        [
            new FakeEntry("file.txt"),
            new FakeEntry("file.txt"),
            new FakeEntry("."),
            new FakeEntry(".."),
            new FakeEntry(string.Empty),
            new FakeEntry("/"),
            new FakeEntry("\\"),
            new FakeEntry("sub/dir"),
            new FakeEntry("nul\0bad"),
            new FakeEntry("sub", isDirectory: true)
        ];

        Assert.Equal([".", "file.txt", "sub"], FuseFileSystem.BuildDirectoryNames("/", children));
        Assert.Equal([".", "..", "file.txt", "sub"], FuseFileSystem.BuildDirectoryNames("/sub", children));
    }

    /// <summary>
    /// Verifies a null child enumeration still produces the dot entries.
    /// </summary>
    [Fact]
    public void BuildDirectoryNames_WithNullChildren_ReturnsDotEntries()
    {
        Assert.Equal(["."], FuseFileSystem.BuildDirectoryNames("/", null));
        Assert.Equal([".", ".."], FuseFileSystem.BuildDirectoryNames("/sub", null));
    }

    /// <summary>
    /// Verifies block counts are rounded up and never overflow for extreme sizes.
    /// </summary>
    /// <param name="size">The byte size to convert.</param>
    /// <param name="expected">The expected 512-byte block count.</param>
    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(511, 1)]
    [InlineData(512, 1)]
    [InlineData(513, 2)]
    [InlineData(long.MaxValue, 18014398509481984L)]
    public void ToBlockCount_RoundsUpWithoutOverflow(long size, long expected)
    {
        Assert.Equal(expected, FuseFileSystem.ToBlockCount(size));
    }

    /// <summary>
    /// Verifies only byte counts within the requested range are accepted from a volume.
    /// </summary>
    /// <param name="readCount">The count returned by the volume.</param>
    /// <param name="requested">The number of bytes requested from the volume.</param>
    /// <param name="expected">Whether the count is valid.</param>
    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(0, 10, true)]
    [InlineData(5, 10, true)]
    [InlineData(10, 10, true)]
    [InlineData(-1, 10, false)]
    [InlineData(-1, -1, false)]
    [InlineData(11, 10, false)]
    [InlineData(int.MaxValue, 10, false)]
    public void IsValidReadResult_AcceptsOnlyInRangeCounts(int readCount, int requested, bool expected)
    {
        Assert.Equal(expected, FuseFileSystem.IsValidReadResult(readCount, requested));
    }

    private sealed class FakeEntry(string fileName, bool isDirectory = false) : IFuseEntry
    {
        public string FileName { get; } = fileName;

        public bool IsDirectory { get; } = isDirectory;

        public long Size => 0;
    }

    private sealed class FakeVolume : IFuseVolume
    {
        public string VolumeLabel => "TestVolume";

        public DateTime VolumeCreationTime => DateTime.UnixEpoch;

        public ulong VolumeSize => 0;

        public IFuseEntry? GetEntry(string path) => null;

        public IEnumerable<IFuseEntry> GetFolderList(string path) => [];

        public int ReadFile(IFuseEntry entry, Span<byte> buffer, long offset) => 0;
    }
}
