// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Text.Json.Serialization;

namespace WinIPTV.Domain
{
    public abstract class Entity
    {
        [JsonIgnore]
        public int Id { get; set; }
    }
}
