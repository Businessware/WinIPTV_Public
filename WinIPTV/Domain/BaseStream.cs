// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace WinIPTV.Domain
{
    public abstract class BaseStream : Entity
    {
        [JsonIgnore]
        public int IptvServiceAccountId { get; set; }

        [JsonIgnore]
        public bool IsFavorite { get; set; }

        [JsonIgnore]
        [NotMapped]
#pragma warning disable IDE1006 // Naming Styles
        public abstract string sid { get; }

        [JsonIgnore]
        [NotMapped]
        public abstract string sname { get; }

        [JsonIgnore]
        [NotMapped]
        public abstract string? stype { get; }
#pragma warning restore IDE1006 // Naming Styles

        protected BaseStream() { }
    }
}
