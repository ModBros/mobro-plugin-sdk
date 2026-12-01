using Microsoft.Extensions.Logging;
using MoBro.Plugin.SDK.Exceptions;
using MoBro.Plugin.SDK.Services;
using Moq;

namespace MoBro.SDK.UnitTests;

public class MoBroFileManagerTests : IDisposable
{
  private readonly string _testDirectoryPath;
  private readonly MoBroFileManager _moBroFileManager;

  public MoBroFileManagerTests()
  {
    Mock<ILogger> mockLogger = new();
    _testDirectoryPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    _moBroFileManager = new MoBroFileManager(_testDirectoryPath, mockLogger.Object);
  }

  [Fact]
  public void WriteAndReadTextTest()
  {
    const string fileName = "test.txt";
    const string content = "Test content";

    Assert.False(_moBroFileManager.Exists(fileName));

    _moBroFileManager.WriteText(fileName, content);

    Assert.True(_moBroFileManager.Exists(fileName));

    var readContent = _moBroFileManager.ReadText(fileName);

    Assert.Equal(content, readContent);
  }

  [Fact]
  public void WriteAndReadBytesTest()
  {
    const string fileName = "test.txt";
    var content = "Test content"u8.ToArray();

    Assert.False(_moBroFileManager.Exists(fileName));

    _moBroFileManager.WriteBytes(fileName, content);

    Assert.True(_moBroFileManager.Exists(fileName));

    var readContent = _moBroFileManager.ReadBytes(fileName);

    Assert.Equal(content, readContent);
  }

  [Fact]
  public void WriteOverwritesExistingFileTest()
  {
    const string fileName = "test.txt";

    _moBroFileManager.WriteText(fileName, "first");
    _moBroFileManager.WriteText(fileName, "second");

    Assert.Equal("second", _moBroFileManager.ReadText(fileName));
  }

  [Fact]
  public void ReadMissingFileThrowsTest()
  {
    Assert.False(_moBroFileManager.Exists("missing.txt"));
    Assert.Throws<FileNotFoundException>(() => _moBroFileManager.ReadText("missing.txt"));
    Assert.Throws<FileNotFoundException>(() => _moBroFileManager.ReadBytes("missing.txt"));
  }

  [Theory]
  [InlineData("../escaped.txt")]
  [InlineData(@"..\escaped.txt")]
  [InlineData("sub/../../escaped.txt")]
  [InlineData("./../escaped.txt")]
  [InlineData("..")]
  public void PathTraversalIsRejectedTest(string fileName)
  {
    Assert.Throws<PluginException>(() => _moBroFileManager.WriteText(fileName, "gotcha"));
    Assert.Throws<PluginException>(() => _moBroFileManager.WriteBytes(fileName, "gotcha"u8.ToArray()));
    Assert.Throws<PluginException>(() => _moBroFileManager.ReadText(fileName));
    Assert.Throws<PluginException>(() => _moBroFileManager.ReadBytes(fileName));
    Assert.Throws<PluginException>(() => _moBroFileManager.Exists(fileName));
    Assert.Throws<PluginException>(() => _moBroFileManager.Delete(fileName));

    Assert.False(File.Exists(Path.Combine(_testDirectoryPath, fileName)));
  }

  [Fact]
  public void AbsolutePathOutsideStorageIsRejectedTest()
  {
    var absolute = Path.Combine(Path.GetTempPath(), "escaped.txt");

    Assert.Throws<PluginException>(() => _moBroFileManager.WriteText(absolute, "gotcha"));
    Assert.False(File.Exists(absolute));
  }

  [Fact]
  public void DeleteOutsideStorageIsRejectedTest()
  {
    var outside = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    File.WriteAllText(outside, "keep me");
    try
    {
      Assert.Throws<PluginException>(() => _moBroFileManager.Delete(outside));
      Assert.Throws<PluginException>(() =>
        _moBroFileManager.Delete(Path.Combine("..", Path.GetFileName(outside))));
      Assert.True(File.Exists(outside));
    }
    finally
    {
      File.Delete(outside);
    }
  }

  [Fact]
  public void SiblingDirectoryWithSharedPrefixIsRejectedTest()
  {
    var fileName = Path.Combine("..", Path.GetFileName(_testDirectoryPath) + "-evil", "escaped.txt");

    Assert.Throws<PluginException>(() => _moBroFileManager.WriteText(fileName, "gotcha"));
  }

  [Fact]
  public void SubDirectoryIsCreatedTest()
  {
    _moBroFileManager.WriteText("sub/text.txt", "content");
    _moBroFileManager.WriteBytes("other/nested/bytes.bin", [1, 2, 3]);

    Assert.Equal("content", _moBroFileManager.ReadText("sub/text.txt"));
    Assert.Equal([1, 2, 3], _moBroFileManager.ReadBytes("other/nested/bytes.bin"));
  }

  [Fact]
  public void DeleteTest()
  {
    _moBroFileManager.WriteText("sub/test.txt", "content");

    Assert.True(_moBroFileManager.Delete("sub/test.txt"));
    Assert.False(_moBroFileManager.Exists("sub/test.txt"));
    Assert.False(_moBroFileManager.Delete("sub/test.txt"));
    Assert.False(_moBroFileManager.Delete("missing.txt"));
  }

  [Theory]
  [InlineData("")]
  [InlineData("   ")]
  public void BlankFileNameIsRejectedTest(string fileName)
  {
    Assert.ThrowsAny<ArgumentException>(() => _moBroFileManager.WriteText(fileName, "content"));
  }

  public void Dispose()
  {
    Directory.Delete(_testDirectoryPath, true);
  }
}