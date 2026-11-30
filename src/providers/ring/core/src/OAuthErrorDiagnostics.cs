using System.Collections.Generic;
using System.Net.Http;
using System.Text;

namespace VideoForensics.Providers.Ring
{
    /// <summary>Builds the diagnostic text logged when Ring's OAuth endpoint rejects a request.</summary>
    internal static class OAuthErrorDiagnostics
    {
        private static readonly string[] DiagnosticHeaderNames = { "Server", "CF-RAY", "Via", "Content-Type", "Retry-After", "WWW-Authenticate" };

        /// <summary>
        /// Lists the response headers that show which server or edge answered. The body is never included,
        /// because a successful body carries tokens.
        /// </summary>
        public static string DescribeHeaders(HttpResponseMessage response)
        {
            var parts = new List<string>();
            foreach (string name in DiagnosticHeaderNames)
            {
                IEnumerable<string> values;
                if (response.Headers.TryGetValues(name, out values) || response.Content.Headers.TryGetValues(name, out values))
                {
                    parts.Add($"{name.ToLowerInvariant()}={string.Join(",", values)}");
                }
            }

            return string.Join(" ", parts);
        }
    }
}
