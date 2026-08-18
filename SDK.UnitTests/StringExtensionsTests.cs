using MoBro.Plugin.SDK.Extensions;

namespace MoBro.SDK.UnitTests;

public class StringExtensionsTests
{
  [Theory]
  // no truncation required
  [InlineData("abc", 10, "abc")]
  [InlineData("abc", 3, "abc")]
  [InlineData("", 5, "")]
  // truncated with ellipsis
  [InlineData("abcdefgh", 5, "ab...")]
  [InlineData("abcdef", 4, "a...")]
  // no room for the ellipsis
  [InlineData("abcdef", 3, "abc")]
  [InlineData("abcdef", 2, "ab")]
  [InlineData("abcdef", 1, "a")]
  // nothing left at all
  [InlineData("abcdef", 0, "")]
  [InlineData("abcdef", -1, "")]
  public void TruncateTest(string input, int maxLength, string expected)
  {
    Assert.Equal(expected, input.Truncate(maxLength));
  }
}
