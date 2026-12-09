using System;
using System.Collections.Generic;

namespace SenacJam.Core.Services.Save
{
    public static class PersistentIdValidator
    {
        public static bool AreUnique(IEnumerable<string> ids, out string invalidId)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
            {
                if (string.IsNullOrWhiteSpace(id) || !seen.Add(id))
                {
                    invalidId = id;
                    return false;
                }
            }
            invalidId = null;
            return true;
        }
    }
}
