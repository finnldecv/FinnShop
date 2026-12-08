using System.Text;

namespace Shop.Infrastructure.Catalog;

internal static class Slugger
{
    public static string Slugify(string name)
    {
        var slug = new StringBuilder();
        foreach (var ch in name.Trim().ToLowerInvariant())
        {
            if (ch is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                slug.Append(ch);
            }
            else if (slug.Length > 0 && slug[^1] != '-')
            {
                slug.Append('-');
            }
        }

        var result = slug.ToString().Trim('-');
        return result.Length == 0 ? "product" : result.Length > 180 ? result[..180].TrimEnd('-') : result;
    }
}
