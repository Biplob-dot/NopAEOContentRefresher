using System.Text;

namespace Nop.Plugin.Misc.AeoContentRefresher.Services.Scanning;

public class HtmlToTextMapper
{
    private readonly int[] _ptToHtml;

    public string PlainText { get; }
    public string OriginalHtml { get; }

    public HtmlToTextMapper(string html)
    {
        OriginalHtml = html ?? string.Empty;
        var sb = new StringBuilder(html?.Length ?? 0);
        var map = new List<int>(html?.Length ?? 0);

        var inTag = false;
        var inScript = false;
        var inStyle = false;

        for (var i = 0; i < OriginalHtml.Length; i++)
        {
            // Detect closing </script> and </style> before skipping block content
            if (inScript && i + 9 <= OriginalHtml.Length &&
                OriginalHtml.AsSpan(i, 9).Equals("</script>", StringComparison.OrdinalIgnoreCase))
            {
                inScript = false;
                inTag = false;
                i += 8;
                continue;
            }

            if (inStyle && i + 8 <= OriginalHtml.Length &&
                OriginalHtml.AsSpan(i, 8).Equals("</style>", StringComparison.OrdinalIgnoreCase))
            {
                inStyle = false;
                inTag = false;
                i += 7;
                continue;
            }

            // Skip all characters inside a script or style block
            if (inScript || inStyle)
                continue;

            if (!inTag && i + 7 <= OriginalHtml.Length &&
                OriginalHtml.AsSpan(i, 7).Equals("<script", StringComparison.OrdinalIgnoreCase))
            {
                inScript = true;
                inTag = true;
                continue;
            }

            if (!inTag && i + 6 <= OriginalHtml.Length &&
                OriginalHtml.AsSpan(i, 6).Equals("<style", StringComparison.OrdinalIgnoreCase))
            {
                inStyle = true;
                inTag = true;
                continue;
            }

            if (inTag && OriginalHtml[i] == '>')
            {
                inTag = false;
                sb.Append(' ');
                map.Add(i);
                continue;
            }

            if (OriginalHtml[i] == '<')
            {
                inTag = true;
                continue;
            }

            if (!inTag)
            {
                sb.Append(OriginalHtml[i]);
                map.Add(i);
            }
        }

        PlainText = sb.ToString();
        _ptToHtml = map.ToArray();
    }

    public int ToHtmlOffset(int plainTextOffset)
    {
        if (plainTextOffset < 0)
            throw new ArgumentOutOfRangeException(nameof(plainTextOffset));

        if (_ptToHtml.Length == 0)
            return 0;

        if (plainTextOffset >= _ptToHtml.Length)
            return _ptToHtml[^1];

        return _ptToHtml[plainTextOffset];
    }

    public static bool IsInsideHtmlAttribute(string html, int offset)
    {
        if (string.IsNullOrEmpty(html) || offset <= 0)
            return false;

        for (var i = offset - 1; i >= 0; i--)
        {
            if (html[i] == '>')
                return false;

            if (html[i] == '<')
                return false;

            if ((html[i] == '"' || html[i] == '\'') && i > 0 && html[i - 1] == '=')
                return true;
        }

        return false;
    }
}
