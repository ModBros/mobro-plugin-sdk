using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;

namespace MoBro.Plugin.SDK.Extensions;

/// <summary>
/// Detects text metric values MoBro sends as no value. Mirrors <c>MetricText</c> in the MoBro service (MoBro.Common) -
/// keep both in sync. MoBro additionally removes HTML tags and caps the length, neither of which is an error.
/// </summary>
internal static class MetricTextExtensions
{
  // what MoBro removes from text values: HTML tags and control characters (except tab and line breaks)
  private static readonly Regex StripRegex = new(@"<[^<>]*>|[\p{Cc}-[\t\n\r]]", RegexOptions.Compiled);

  private static readonly JsonDocumentOptions JsonOptions = new()
  {
    AllowTrailingCommas = true,
    CommentHandling = JsonCommentHandling.Skip
  };

  private static readonly XmlReaderSettings XmlSettings = new()
  {
    DtdProcessing = DtdProcessing.Prohibit,
    XmlResolver = null,
    IgnoreComments = true,
    IgnoreWhitespace = true
  };

  private static readonly HashSet<string> HtmlElements = new(StringComparer.OrdinalIgnoreCase)
  {
    "a", "abbr", "address", "area", "article", "aside", "audio", "b", "base", "bdi", "bdo", "blockquote", "body",
    "br", "button", "canvas", "caption", "center", "cite", "code", "col", "colgroup", "data", "datalist", "dd", "del",
    "details", "dfn", "dialog", "div", "dl", "dt", "em", "embed", "fieldset", "figcaption", "figure", "font",
    "footer", "form", "frame", "frameset", "h1", "h2", "h3", "h4", "h5", "h6", "head", "header", "hgroup", "hr",
    "html", "i", "iframe", "img", "input", "ins", "kbd", "label", "legend", "li", "link", "main", "map", "mark",
    "marquee", "menu", "meta", "meter", "nav", "noscript", "object", "ol", "optgroup", "option", "output", "p",
    "param", "picture", "pre", "progress", "q", "rp", "rt", "ruby", "s", "samp", "script", "search", "section",
    "select", "slot", "small", "source", "span", "strong", "style", "sub", "summary", "sup", "table", "tbody", "td",
    "template", "textarea", "tfoot", "th", "thead", "time", "title", "tr", "track", "u", "ul", "var", "video", "wbr"
  };

  /// <summary>
  /// Whether the value is a JSON object or array, or an XML document (plain HTML markup is not XML here) - either
  /// as it is, or once MoBro removed its HTML tags (e.g. '&lt;b&gt;{"a": 1}&lt;/b&gt;').
  /// </summary>
  internal static bool IsJsonOrXml(this string value)
  {
    return IsJsonOrXmlAsIs(value) ||
           IsJsonOrXmlAsIs(StripRegex.Replace(value, string.Empty).Replace("<", string.Empty));
  }

  private static bool IsJsonOrXmlAsIs(string value)
  {
    var trimmed = value.AsSpan().Trim();
    return IsJson(trimmed) || IsXml(trimmed);
  }

  private static bool IsJson(ReadOnlySpan<char> value)
  {
    // only objects and arrays - a bare JSON string or number is just text
    if (value is not (['{', .., '}'] or ['[', .., ']'])) return false;
    try
    {
      using var _ = JsonDocument.Parse(value.ToString(), JsonOptions);
      return true;
    }
    // ArgumentException: half a surrogate pair (e.g. a cut off emoji) can't be transcoded, so it isn't JSON
    catch (Exception e) when (e is JsonException or ArgumentException)
    {
      return false;
    }
  }

  // a well-formed XML document with a declaration or an element that isn't HTML
  private static bool IsXml(ReadOnlySpan<char> value)
  {
    if (value is not ['<', .., '>']) return false;
    try
    {
      using var reader = XmlReader.Create(new StringReader(value.ToString()), XmlSettings);
      var isXml = false;
      while (reader.Read())
      {
        isXml |= reader.NodeType is XmlNodeType.XmlDeclaration ||
                 (reader.NodeType is XmlNodeType.Element && !HtmlElements.Contains(reader.Name));
      }

      return isXml;
    }
    catch (XmlException)
    {
      return false;
    }
  }
}
