// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Xml.Linq;

namespace WinIPTV.Helpers
{
    public static class SvgColorEditor
    {
        public static string ReplaceCurrentColor(string svgContent, string hexColor)
        {
            if (!string.IsNullOrWhiteSpace(hexColor) && hexColor.StartsWith('#'))
            {
                var doc = XDocument.Parse(svgContent);

                foreach (var element in doc.Descendants())
                {
                    ReplaceAttr(element, "fill", hexColor);
                    ReplaceAttr(element, "stroke", hexColor);

                    if (element.Attribute("style") is XAttribute styleAttr)
                    {
                        var style = styleAttr.Value
                            .Replace("fill:currentColor", $"fill:{hexColor}", StringComparison.OrdinalIgnoreCase)
                            .Replace("stroke:currentColor", $"stroke:{hexColor}", StringComparison.OrdinalIgnoreCase);

                        styleAttr.Value = style;
                    }
                }

                return doc.ToString(SaveOptions.DisableFormatting);
            }

            throw new ArgumentException("Invalid hex color.");
        }

        private static void ReplaceAttr(XElement element, string attrName, string hexColor)
        {
            if (element.Attribute(attrName) is XAttribute attr &&
                attr.Value.Equals("currentColor", StringComparison.OrdinalIgnoreCase))
            {
                attr.Value = hexColor;
            }
        }
    }
}
