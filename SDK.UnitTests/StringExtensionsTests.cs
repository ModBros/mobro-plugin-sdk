using MoBro.Plugin.SDK.Enums;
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

  [Theory]
  [InlineData("usd", true)]
  [InlineData("USD", true)]
  [InlineData("0", false)]
  [InlineData("usd,eur", false)]
  [InlineData("xyz", false)]
  [InlineData(null, false)]
  public void IsCoreIdOnlyAcceptsNamesTest(string? id, bool expected)
  {
    // MoBro resolves core ids by name only - Enum.TryParse would also take numbers and comma separated names
    Assert.Equal(expected, id.IsCoreId<CoreMetricTypeCurrency>());
  }
}
